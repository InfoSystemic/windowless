/* winfs: makes chosen folders behave like Windows ones for the program it is loaded into (LD_PRELOAD).
   - names match without regard to upper and lower case, and "\" works like "/"
   - folders are listed alphabetically, as NTFS does
   - sandboxes may share files (hard links), so that a second one costs almost no disk: whoever changes such a file gets a copy of
     their own first, otherwise the change would show up in all the others
   Only paths below the folders in $WINFS_ROOTS (separated by ":") are touched. */
#define _GNU_SOURCE
#include <dirent.h>
#include <dlfcn.h>
#include <errno.h>
#include <fcntl.h>
#include <limits.h>
#include <pthread.h>
#include <stdarg.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <strings.h>
#include <sys/inotify.h>
#include <sys/stat.h>
#include <sys/statfs.h>
#include <sys/statvfs.h>
#include <sys/syscall.h>
#include <sys/time.h>
#include <time.h>
#include <unistd.h>
#include <utime.h>

#define REAL(name) ({ static __typeof__(&name) f; if (!f) f = (__typeof__(&name))dlsym(RTLD_NEXT, #name); f; })
static char *roots[32]; static size_t rootlen[32]; static int nroots; static pthread_once_t once = PTHREAD_ONCE_INIT;
static pthread_mutex_t lock = PTHREAD_MUTEX_INITIALIZER;

static void init(void) {
    char *e = getenv("WINFS_ROOTS"); if (!e) return; e = strdup(e);
    for (char *s = strtok(e, ":"); s && nroots < 32; s = strtok(NULL, ":")) { roots[nroots] = s; rootlen[nroots++] = strlen(s); }
}
static int below_root(const char *p) {
    pthread_once(&once, init);
    for (int i = 0; i < nroots; i++) if (!strncasecmp(p, roots[i], rootlen[i]) && (p[rootlen[i]] == '/' || !p[rootlen[i]])) return 1;
    return 0;
}
static int up(int c) { return c >= 'a' && c <= 'z' ? c - 32 : c; }
static int namecmp(const char *a, const char *b) { while (*a && up((unsigned char)*a) == up((unsigned char)*b)) a++, b++; return up((unsigned char)*a) - up((unsigned char)*b); }
static int byname(const void *a, const void *b) { int c = namecmp(*(char *const *)a, *(char *const *)b); return c ? c : strcmp(*(char *const *)a, *(char *const *)b); }

/* One remembered, sorted listing per folder; read again when the folder has changed. File times move in steps of a few
   milliseconds, so a listing read right after a change is "unsettled" and is not trusted a second time. */
struct listing { char *dir; struct timespec mt; ino_t ino; int settled; char **names; int n; struct listing *next; };
#define BUCKETS 4096
static struct listing *table[BUCKETS];
static unsigned hash(const char *s) { unsigned h = 5381; while (*s) h = h * 33 ^ (unsigned char)*s++; return h % BUCKETS; }
static int rawstat(const char *p, struct stat *st) { return syscall(SYS_newfstatat, AT_FDCWD, p, st, 0); }
static int there(const char *p) { struct stat st; return !syscall(SYS_newfstatat, AT_FDCWD, p, &st, AT_SYMLINK_NOFOLLOW); }

static int lookup(const char *dir, const char *name, char *out) {          /* 1 = found; the real spelling goes to out */
    struct stat st; if (rawstat(dir, &st) || !S_ISDIR(st.st_mode)) return 0;
    int hit = 0; pthread_mutex_lock(&lock);
    unsigned h = hash(dir); struct listing *l = table[h]; while (l && strcmp(l->dir, dir)) l = l->next;
    if (!l) { l = calloc(1, sizeof *l); l->dir = strdup(dir); l->next = table[h]; table[h] = l; l->ino = 0; }
    if (!l->settled || l->ino != st.st_ino || l->mt.tv_sec != st.st_mtim.tv_sec || l->mt.tv_nsec != st.st_mtim.tv_nsec) {
        for (int i = 0; i < l->n; i++) free(l->names[i]); free(l->names); l->names = NULL; l->n = 0; int cap = 0;
        DIR *d = REAL(opendir)(dir); struct dirent *e;
        if (d) { while ((e = REAL(readdir)(d))) { if (l->n == cap) l->names = realloc(l->names, (cap = cap ? cap * 2 : 64) * sizeof(char *)); l->names[l->n++] = strdup(e->d_name); } REAL(closedir)(d); }
        qsort(l->names, l->n, sizeof(char *), byname); l->ino = st.st_ino; l->mt = st.st_mtim;
        struct timespec now; clock_gettime(CLOCK_REALTIME, &now);
        l->settled = (now.tv_sec - st.st_mtim.tv_sec) * 1000 + (now.tv_nsec - st.st_mtim.tv_nsec) / 1000000 > 100;
    }
    int lo = 0, hi = l->n - 1;
    while (lo <= hi) { int m = (lo + hi) / 2, c = namecmp(name, l->names[m]); if (!c) { strcpy(out, l->names[m]); hit = 1; break; } if (c < 0) hi = m - 1; else lo = m + 1; }
    pthread_mutex_unlock(&lock); return hit;
}
static const char *fix(const char *p, char *buf) {
    if (!p || !*p) return p;
    char w[PATH_MAX]; size_t n = strlen(p); if (n >= PATH_MAX - 1) return p;
    int bs = strchr(p, '\\') != NULL; strcpy(w, p); if (bs) for (char *c = w; *c; c++) if (*c == '\\') *c = '/';
    char *s = w; if (((s[0] | 32) >= 'a' && (s[0] | 32) <= 'z') && s[1] == ':' && s[2] == '/') s += 2;
    if (s[0] != '/' || !below_root(s)) return p;
    int saved = errno;
    if (there(s)) { errno = saved; if (s == w && !bs) return p; strcpy(buf, s); return buf; }
    size_t o = 0; buf[0] = 0; char *q = s; int lost = 0;
    while (*q) {
        while (*q == '/') q++; if (!*q) break;
        char *e = strchrnul(q, '/'); size_t k = e - q; if (k > NAME_MAX || o + k + 2 >= PATH_MAX) { errno = saved; return p; }
        char part[NAME_MAX + 1], real[NAME_MAX + 1]; memcpy(part, q, k); part[k] = 0;
        size_t before = o; buf[o++] = '/'; strcpy(buf + o, part);
        if (!lost && strcmp(part, ".") && strcmp(part, "..") && !there(buf)) {
            buf[before] = 0; const char *dir = before ? buf : "/";
            if (lookup(dir, part, real)) { buf[before] = '/'; strcpy(buf + o, real); } else { lost = 1; buf[before] = '/'; strcpy(buf + o, part); }
        }
        o += strlen(buf + o); q = e;
    }
    if (!o) strcpy(buf, "/");
    errno = saved; return buf;
}
#define FIX(p) char _b_##p[PATH_MAX]; p = fix(p, _b_##p)
#define W1(ret, name, decl, args) ret name decl { FIX(path); return REAL(name) args; }

/* Before a file is changed: if other names (sandboxes) share it, put a copy of our own in its place. "Empty" = it is about to be emptied anyway. */
static pthread_mutex_t olock = PTHREAD_MUTEX_INITIALIZER;
static void own(const char *p, int empty) {
    struct stat st; int saved = errno; if (!p || p[0] != '/' || !below_root(p) || rawstat(p, &st) || !S_ISREG(st.st_mode) || st.st_nlink < 2) { errno = saved; return; }
    pthread_mutex_lock(&olock);
    char r[PATH_MAX], t[PATH_MAX + 32]; static int n;
    if (!rawstat(p, &st) && st.st_nlink > 1 && REAL(realpath)(p, r)) {
        snprintf(t, sizeof t, "%s.own%d.%d", r, (int)getpid(), n++);
        int in = REAL(open)(r, O_RDONLY | O_CLOEXEC), out = REAL(open)(t, O_WRONLY | O_CREAT | O_EXCL | O_CLOEXEC, st.st_mode & 07777), good = in >= 0 && out >= 0;
        if (good && !empty) { char b[65536]; ssize_t k; while ((k = read(in, b, sizeof b)) > 0) if (write(out, b, k) != k) { good = 0; break; } if (k < 0) good = 0; }
        if (good) { fchmod(out, st.st_mode & 07777); struct timespec w[2] = { st.st_atim, st.st_mtim }; futimens(out, w); }
        if (in >= 0) close(in); if (out >= 0) close(out);
        if (!good || REAL(rename)(t, r)) REAL(unlink)(t);
    }
    pthread_mutex_unlock(&olock); errno = saved;
}
#define WRITES(fl) (((fl) & O_ACCMODE) != O_RDONLY || ((fl) & O_TRUNC))
#define OWN(fl) if (WRITES(fl)) own(path, (fl) & O_TRUNC)

int open(const char *path, int fl, ...) { mode_t m = 0; if (fl & (O_CREAT | __O_TMPFILE)) { va_list a; va_start(a, fl); m = va_arg(a, mode_t); va_end(a); } FIX(path); OWN(fl); return REAL(open)(path, fl, m); }
int open64(const char *path, int fl, ...) { mode_t m = 0; if (fl & (O_CREAT | __O_TMPFILE)) { va_list a; va_start(a, fl); m = va_arg(a, mode_t); va_end(a); } FIX(path); OWN(fl); return REAL(open64)(path, fl, m); }
int openat(int d, const char *path, int fl, ...) { mode_t m = 0; if (fl & (O_CREAT | __O_TMPFILE)) { va_list a; va_start(a, fl); m = va_arg(a, mode_t); va_end(a); } FIX(path); OWN(fl); return REAL(openat)(d, path, fl, m); }
#define C1(ret, name, decl, args, when, empty) ret name decl { FIX(path); if (when) own(path, empty); return REAL(name) args; }
int openat64(int d, const char *path, int fl, ...) { mode_t m = 0; if (fl & (O_CREAT | __O_TMPFILE)) { va_list a; va_start(a, fl); m = va_arg(a, mode_t); va_end(a); } FIX(path); OWN(fl); return REAL(openat64)(d, path, fl, m); }
C1(int, creat, (const char *path, mode_t m), (path, m), 1, 1)
C1(int, creat64, (const char *path, mode_t m), (path, m), 1, 1)
C1(FILE *, fopen, (const char *path, const char *m), (path, m), m[0] != 'r' || strchr(m, '+'), m[0] == 'w')
C1(FILE *, fopen64, (const char *path, const char *m), (path, m), m[0] != 'r' || strchr(m, '+'), m[0] == 'w')
W1(int, stat, (const char *path, struct stat *s), (path, s))
W1(int, stat64, (const char *path, struct stat64 *s), (path, s))
W1(int, lstat, (const char *path, struct stat *s), (path, s))
W1(int, lstat64, (const char *path, struct stat64 *s), (path, s))
int fstatat(int d, const char *path, struct stat *s, int f) { FIX(path); return REAL(fstatat)(d, path, s, f); }
int fstatat64(int d, const char *path, struct stat64 *s, int f) { FIX(path); return REAL(fstatat64)(d, path, s, f); }
int statx(int d, const char *path, int f, unsigned m, struct statx *s) { FIX(path); return REAL(statx)(d, path, f, m, s); }
W1(int, access, (const char *path, int m), (path, m))
int faccessat(int d, const char *path, int m, int f) { FIX(path); return REAL(faccessat)(d, path, m, f); }
W1(int, mkdir, (const char *path, mode_t m), (path, m))
W1(int, rmdir, (const char *path), (path))
W1(int, unlink, (const char *path), (path))
C1(int, chmod, (const char *path, mode_t m), (path, m), 1, 0)
W1(int, chdir, (const char *path), (path))
C1(int, utime, (const char *path, const struct utimbuf *t), (path, t), 1, 0)
C1(int, utimes, (const char *path, const struct timeval t[2]), (path, t), 1, 0)
int utimensat(int d, const char *path, const struct timespec t[2], int f) { FIX(path); own(path, 0); return REAL(utimensat)(d, path, t, f); }
C1(int, truncate, (const char *path, off_t n), (path, n), 1, 0)
C1(int, truncate64, (const char *path, off64_t n), (path, n), 1, 0)
W1(ssize_t, readlink, (const char *path, char *b, size_t n), (path, b, n))
W1(char *, realpath, (const char *path, char *r), (path, r))
W1(int, statfs, (const char *path, struct statfs *s), (path, s))
W1(int, statfs64, (const char *path, struct statfs64 *s), (path, s))
W1(int, statvfs, (const char *path, struct statvfs *s), (path, s))
W1(int, statvfs64, (const char *path, struct statvfs64 *s), (path, s))
int inotify_add_watch(int fd, const char *path, uint32_t m) { FIX(path); return REAL(inotify_add_watch)(fd, path, m); }
int rename(const char *path, const char *to) { FIX(path); FIX(to); return REAL(rename)(path, to); }
int link(const char *path, const char *to) { FIX(path); FIX(to); return REAL(link)(path, to); }
int symlink(const char *path, const char *to) { FIX(to); return REAL(symlink)(path, to); }

/* Folder listings in alphabetical order. */
struct sorted { DIR *d; struct dirent **e; int n, i; struct sorted *next; };
static struct sorted *open_dirs; static pthread_mutex_t dlock = PTHREAD_MUTEX_INITIALIZER;
static int byent(const void *a, const void *b) { const struct dirent *x = *(struct dirent *const *)a, *y = *(struct dirent *const *)b; int c = namecmp(x->d_name, y->d_name); return c ? c : strcmp(x->d_name, y->d_name); }
DIR *opendir(const char *path) {
    FIX(path); DIR *d = REAL(opendir)(path); if (!d || path[0] != '/' || !below_root(path)) return d;
    struct sorted *s = calloc(1, sizeof *s); s->d = d; int cap = 0; struct dirent *e;
    while ((e = REAL(readdir)(d))) { if (s->n == cap) s->e = realloc(s->e, (cap = cap ? cap * 2 : 64) * sizeof *s->e); struct dirent *c = malloc(sizeof *c); memcpy(c, e, e->d_reclen < sizeof *c ? e->d_reclen : sizeof *c); s->e[s->n++] = c; }
    qsort(s->e, s->n, sizeof *s->e, byent);
    pthread_mutex_lock(&dlock); s->next = open_dirs; open_dirs = s; pthread_mutex_unlock(&dlock); errno = 0; return d;
}
static struct sorted *find(DIR *d) { pthread_mutex_lock(&dlock); struct sorted *s = open_dirs; while (s && s->d != d) s = s->next; pthread_mutex_unlock(&dlock); return s; }
struct dirent *readdir(DIR *d) { struct sorted *s = find(d); return s ? (s->i < s->n ? s->e[s->i++] : NULL) : REAL(readdir)(d); }
struct dirent64 *readdir64(DIR *d) { struct sorted *s = find(d); return s ? (s->i < s->n ? (struct dirent64 *)s->e[s->i++] : NULL) : REAL(readdir64)(d); }
#pragma GCC diagnostic ignored "-Wdeprecated-declarations"
int readdir_r(DIR *d, struct dirent *b, struct dirent **r) { struct sorted *s = find(d); if (!s) return REAL(readdir_r)(d, b, r); if (s->i < s->n) { memcpy(b, s->e[s->i++], sizeof *b); *r = b; } else *r = NULL; return 0; }
void rewinddir(DIR *d) { struct sorted *s = find(d); if (s) s->i = 0; REAL(rewinddir)(d); }
int closedir(DIR *d) {
    pthread_mutex_lock(&dlock); struct sorted **p = &open_dirs; while (*p && (*p)->d != d) p = &(*p)->next; struct sorted *s = *p; if (s) *p = s->next; pthread_mutex_unlock(&dlock);
    if (s) { for (int i = 0; i < s->n; i++) free(s->e[i]); free(s->e); free(s); } return REAL(closedir)(d);
}
