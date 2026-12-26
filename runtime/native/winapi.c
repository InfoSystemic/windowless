/* winapi: the few Windows system functions the site calls directly, answered with Linux facts.
   Handles are only numbers here: -1 is this process, -2 this thread, THREAD|tid a certain thread. */
#define _GNU_SOURCE
#include <dirent.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/resource.h>
#include <sys/syscall.h>
#include <sys/time.h>
#include <time.h>
#include <unistd.h>
typedef intptr_t H; typedef int B;
#define THREAD ((H)1 << 40)
#define EPOCH 116444736000000000LL                       /* 1601 to 1970 in steps of 100 ns, the way Windows counts */
static int64_t tv(struct timeval t) { return t.tv_sec * 10000000LL + t.tv_usec * 10; }
static int64_t now100(void) { struct timespec t; clock_gettime(CLOCK_REALTIME, &t); return EPOCH + t.tv_sec * 10000000LL + t.tv_nsec / 100; }
static uint64_t field(const char *file, const char *key) { char l[256]; uint64_t v = 0; size_t n = strlen(key); FILE *f = fopen(file, "r"); if (!f) return 0; while (fgets(l, sizeof l, f)) if (!strncmp(l, key, n)) { v = strtoull(l + n, NULL, 10); break; } fclose(f); return v; }
static uint64_t number(const char *file, uint64_t other) { char l[64]; FILE *f = fopen(file, "r"); if (!f) return other; char *r = fgets(l, sizeof l, f); fclose(f); return r && *l >= '0' && *l <= '9' ? strtoull(l, NULL, 10) : other; }
/* ticks of CPU time from a "stat" file: which = 14 for user, 15 for system, 22 for the start time */
static uint64_t statfield(const char *file, int which) { char b[1024]; FILE *f = fopen(file, "r"); if (!f) return 0; size_t n = fread(b, 1, sizeof b - 1, f); fclose(f); b[n] = 0; char *p = strrchr(b, ')'); if (!p) return 0; int i = 2; char *s; for (char *t = strtok_r(p + 1, " ", &s); t; t = strtok_r(NULL, " ", &s)) if (++i == which) return strtoull(t, NULL, 10); return 0; }

H GetCurrentProcess(void) { return -1; }
H GetCurrentThread(void) { return -2; }
B CloseHandle(H h) { return 1; }
H OpenThread(uint32_t access, B inherit, uint32_t tid) { return THREAD | tid; }
B DuplicateHandle(H sp, H h, H tp, H *out, uint32_t a, B i, uint32_t o) { *out = h == -2 ? THREAD | syscall(SYS_gettid) : h; return 1; }
B IsWow64Process(H h, B *r) { *r = 0; return 1; }
H CreateFileW(const void *n, uint32_t a, uint32_t s, H sec, uint32_t c, uint32_t f, H t) { return -1; }
H CreateFileA(const void *n, uint32_t a, uint32_t s, H sec, uint32_t c, uint32_t f, H t) { return -1; }
uint32_t GetFinalPathNameByHandleW(H h, void *b, uint32_t n, uint32_t f) { return 0; }
uint32_t GetFinalPathNameByHandleA(H h, void *b, uint32_t n, uint32_t f) { return 0; }
B GetProcessHandleCount(H h, uint32_t *n) { DIR *d = opendir("/proc/self/fd"); *n = 0; if (d) { while (readdir(d)) ++*n; closedir(d); } return 1; }
B GetProcessTimes(H h, int64_t *c, int64_t *e, int64_t *k, int64_t *u) {
    struct rusage r; getrusage(RUSAGE_SELF, &r); *k = tv(r.ru_stime); *u = tv(r.ru_utime); *e = 0;
    struct timespec up; clock_gettime(CLOCK_BOOTTIME, &up); double age = up.tv_sec + up.tv_nsec / 1e9 - (double)statfield("/proc/self/stat", 22) / sysconf(_SC_CLK_TCK); *c = now100() - (int64_t)(age * 1e7); return 1; }
static int64_t threadtime(H h, int64_t *k, int64_t *u) {
    if (h == -2 || h == (THREAD | syscall(SYS_gettid))) { struct rusage r; getrusage(RUSAGE_THREAD, &r); *k = tv(r.ru_stime); *u = tv(r.ru_utime); }
    else { char p[64]; int64_t t = 10000000LL / sysconf(_SC_CLK_TCK); snprintf(p, sizeof p, "/proc/self/task/%d/stat", (int)(h & 0xffffffff)); *u = statfield(p, 14) * t; *k = statfield(p, 15) * t; }
    return *k + *u; }
B GetThreadTimes(H h, int64_t *c, int64_t *e, int64_t *k, int64_t *u) { *c = *e = 0; threadtime(h, k, u); return 1; }
B QueryThreadCycleTime(H h, uint64_t *c) { int64_t k, u; *c = threadtime(h, &k, &u) * 250; return 1; }         /* as if 2.5 GHz */
B GetSystemTimes(int64_t *idle, int64_t *kernel, int64_t *user) { uint64_t v[7] = {0}; FILE *f = fopen("/proc/stat", "r"); if (f) { if (fscanf(f, "cpu %lu %lu %lu %lu %lu %lu %lu", v, v + 1, v + 2, v + 3, v + 4, v + 5, v + 6) < 4) v[0] = 0; fclose(f); }
    int64_t t = 10000000LL / sysconf(_SC_CLK_TCK); *idle = (v[3] + v[4]) * t; *user = (v[0] + v[1]) * t; *kernel = (v[2] + v[5] + v[6]) * t + *idle; return 1; }
struct memstatus { uint32_t len, load; uint64_t total, avail, tpage, apage, tvirt, avirt, ext; };
B GlobalMemoryStatusEx(struct memstatus *m) { uint64_t t = field("/proc/meminfo", "MemTotal:") * 1024, a = field("/proc/meminfo", "MemAvailable:") * 1024, lim = number("/sys/fs/cgroup/memory.max", t), used = number("/sys/fs/cgroup/memory.current", 0);
    if (lim < t) { t = lim; if (t - used < a) a = t > used ? t - used : 0; } m->total = m->tpage = t; m->avail = m->apage = a; m->load = t ? (uint32_t)((t - a) * 100 / t) : 0; m->tvirt = m->avirt = 1ULL << 47; m->ext = 0; return 1; }
struct memcounters { uint32_t cb, faults; uint64_t peakws, ws, q[4], page, peakpage, priv; };
B GetProcessMemoryInfo(H h, struct memcounters *m, uint32_t size) { struct rusage r; getrusage(RUSAGE_SELF, &r); m->faults = r.ru_minflt + r.ru_majflt; m->ws = field("/proc/self/status", "VmRSS:") * 1024; m->peakws = field("/proc/self/status", "VmHWM:") * 1024; memset(m->q, 0, sizeof m->q);
    m->page = field("/proc/self/status", "VmData:") * 1024; m->peakpage = m->page; if (size >= sizeof *m) m->priv = field("/proc/self/status", "RssAnon:") * 1024; return 1; }
B K32GetProcessMemoryInfo(H h, struct memcounters *m, uint32_t size) { return GetProcessMemoryInfo(h, m, size); }
/* Rising IDs built from the time, as Windows makes them */
int32_t UuidCreateSequential(uint8_t *g) { static uint8_t node[8]; static int64_t last; static int lock; if (!node[7]) { FILE *f = fopen("/dev/urandom", "r"); if (f) { if (fread(node, 1, 8, f) != 8) node[0] = 1; fclose(f); } node[0] = (node[0] & 0x3f) | 0x80; node[2] |= 1; node[7] |= 1; }
    while (__sync_lock_test_and_set(&lock, 1)); int64_t t = now100() + 5748192000000000LL; if (t <= last) t = last + 1; last = t; __sync_lock_release(&lock);
    uint32_t a = (uint32_t)t; uint16_t b = (uint16_t)(t >> 32), c = (uint16_t)((t >> 48) & 0xfff) | 0x1000; memcpy(g, &a, 4); memcpy(g + 4, &b, 2); memcpy(g + 6, &c, 2); memcpy(g + 8, node, 8); return 0; }
B LogonUserW(const void *u, const void *d, const void *p, int t, int pr, H *h) { *h = 0; return 0; }          /* no Windows accounts here */
B LogonUserA(const void *u, const void *d, const void *p, int t, int pr, H *h) { *h = 0; return 0; }
B LogonUser(const void *u, const void *d, const void *p, int t, int pr, H *h) { *h = 0; return 0; }
B RevertToSelf(void) { return 1; }
B IsDebuggerPresent(void) { return 0; }                                                                      /* the compiler for add-ons asks */
void OutputDebugString(const void *s) { } void OutputDebugStringA(const void *s) { } void OutputDebugStringW(const void *s) { }
uint32_t GetCurrentProcessId(void) { return getpid(); } H GetConsoleWindow(void) { return 0; } uint32_t SetErrorMode(uint32_t m) { return 0; }
B QueryPerformanceFrequency(int64_t *f) { *f = 1000000000; return 1; } B QueryPerformanceCounter(int64_t *n) { struct timespec t; clock_gettime(CLOCK_MONOTONIC, &t); *n = t.tv_sec * 1000000000LL + t.tv_nsec; return 1; }
struct sysinfo_w { uint16_t arch, r; uint32_t page; void *lo, *hi; uint64_t mask; uint32_t cpus, type, gran; uint16_t level, rev; };
void GetNativeSystemInfo(struct sysinfo_w *s) { memset(s, 0, sizeof *s); s->arch = 9; s->page = 4096; s->lo = (void *)65536; s->hi = (void *)0x7ffffffeffffLL; s->cpus = sysconf(_SC_NPROCESSORS_ONLN); s->mask = s->cpus > 63 ? ~0ULL : (1ULL << s->cpus) - 1; s->type = 8664; s->gran = 65536; }
void GetSystemInfo(struct sysinfo_w *s) { GetNativeSystemInfo(s); }
int32_t ExtractIconEx(const void *f, int32_t i, H *big, H *small, int32_t n) { return 0; } B DestroyIcon(H h) { return 1; }       /* no icons inside files here */
B MiniDumpWriteDump(H p, int id, H f, int t, void *e, void *u, void *c) { return 0; }
void CopyMemory(void *d, const void *s, size_t n) { memcpy(d, s, n); } void MoveMemory(void *d, const void *s, size_t n) { memmove(d, s, n); }
void RtlMoveMemory(void *d, const void *s, size_t n) { memmove(d, s, n); } void FillMemory(void *d, size_t n, uint8_t v) { memset(d, v, n); } void ZeroMemory(void *d, size_t n) { memset(d, 0, n); }

// ---- fonts for PDF files. The site calls the Linux font library itself, but with 32-bit numbers where the 64-bit library
// expects 64-bit ones: a length would be read half from memory that belongs to something else. These two pass it on properly.
#include <dlfcn.h>
static void *font(const char *name) { static void *lib; if (!lib) lib = dlopen("libfreetype.so.6", RTLD_NOW | RTLD_GLOBAL); return lib ? dlsym(lib, name) : 0; }
int32_t acu_FT_Load_Sfnt_Table(void *face, uint32_t tag, int32_t offset, uint8_t *buffer, uint32_t *length) {
  static int (*real)(void *, unsigned long, long, uint8_t *, unsigned long *); if (!real) real = font("FT_Load_Sfnt_Table"); if (!real) return 1;
  unsigned long n = length ? *length : 0; int r = real(face, tag, offset, buffer, length ? &n : 0); if (length) *length = (uint32_t)n; return r; }
int32_t acu_FT_New_Face(void *library, const char *path, int32_t index, void **face) {
  static int (*real)(void *, const char *, long, void **); if (!real) real = font("FT_New_Face"); return real ? real(library, path, index, face) : 1; }
// "I am done with fonts" would also take them away from the drawing library in the same process.
void acu_FcFini(void) { }
