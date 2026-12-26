# What was checked on the real site

Acumatica ERP 2026 R2, build 26.201.0265, with the sample company "SalesDemo", PostgreSQL 18, on Debian 13. Measured on 2026-12-25 with a limit of 4 processors and 8 GB of memory, on a server with Intel Xeon Gold 6242 processors (2.8 GHz) that had other work to do at the same time. Your own numbers will differ.

## A new installation, only on Linux

From the original installer file (MSI) to the first sign-in, nothing from Windows involved, no errors. Done several times, the last time on a server that had nothing on it but Ubuntu 24.04: 4 processors, 8 GB of memory, no swap (a virtual machine; its memory is slower than that of a usual rented server).

| | on the empty server, two complete runs |
|---|---:|
| Build the image from public sources | 7 minutes |
| Unpack the installer | 40 seconds |
| Create the database with the sample company, with Acumatica's own installer | 16 and 18 minutes |
| Corrections and statistics for the database | 1½ minutes |
| Prepare everything that is slow the first time, with the index for the search (15 and 18 minutes of it); needed once | 33 and 41 minutes |
| Create the first sandbox from it | 26 seconds |
| **Together, from the installer file to the first sandbox** | **60 and 69 minutes** |
| Most memory used at any moment | 5.3 of 8 GB |

Cut off in the middle and started again, it goes on with the last finished step.

## A small company, by hand in the browser

New customer, sales order over $2,500, shipment confirmed, invoice released, printed, posted to the general ledger: debit and credit $2,500, cost of goods $1,225.84. The same again through the web service interface by an independent tester, with a payment: balance zero, all postings there.

## Every entry of the menu, opened in a browser

The administrator's menu in the sample company has 1,932 entries. All of them were opened, 1,883 of them without an error:

| | in the menu | open without an error | asks for something that isn't in the installer | other |
|---|---:|---:|---:|---|
| Screens | 896 | 870 | 18 | 3 portal pages that want a portal user, 3 open but the browser reports a script error (`EP102000`, `EP408200`, `FS300300`), one needs an outside service, one opens only from a record |
| Lists (inquiries) | 538 | 534 | 1 | 3 without a title, for the vendor portal, don't finish |
| Reports | 350 | 344 | 6 | |
| Dashboards | 71 | 71 | 0 | |
| Older pages ("classic") | 45 | 33 | 10 | 2 open only from another page |
| Financial reports | 22 | 22 | 0 | |
| Pivot tables | 10 | 9 | 1 | |

Another 360 pages of the product aren't in this menu, mostly because their features are off in the sample company. Most of them were tried by their addresses; the answers are the expected ones ("not available"). One of them, the list "CIS Payment Details" (AP407800), makes a restart of the sandbox necessary. Don't open it.

"Open" means: the page shows its fields, tables or charts, no error from the server, no script error. For all dashboards, pivot tables, financial reports and older pages, and for 110 screens and lists picked at random, a picture was looked at as well, and the check included errors that a page keeps to itself. Whether every button does the right thing was not checked page by page. Three screens and one list belong to Business Events and need the message server.

## What people do with a sandbox

| | |
|---|---|
| Publish a customization project with its own code | works; a second version replaces the first; code with a mistake is refused with file, line and reason; take it away again: works |
| PDF of an invoice, Excel export of a list, OData, web services | work |
| Profit and loss statement for a period | 12 seconds, the sums are right |
| Search in the top bar (customers, invoices, orders) | works. It needs its index once, which the first installation builds: 127,000 entries in 3 minutes |
| Snapshot of a tenant: prepare, export (167 MB), import, restore into a new tenant | works; the same number of records in the five tables compared, sign-in there works |
| Import from Excel: 20 journal lines, 20 stock items | works, no errors |
| Attach a file and get it back | the same checksum |
| Send an invoice by e-mail | the message with its PDF waits in the outbox (nothing was sent) |
| Live connection (WebSocket) through a proxy | works |
| Business Event with RabbitMQ: the demo event "Case owner changed", switched on in the browser | 2 seconds after a case gets an owner, the e-mail is in the outbox, with customer, contact and link |
| Scheduler, switched on for a test (it is off in these sandboxes, so that nothing is sent) | a schedule for every minute ran every minute |
| Push notification with RabbitMQ to a web address, set up in the browser | 1 to 3 seconds after a customer is saved, the old and the new values arrive |
| Two sandboxes from one installation, files shared | one doesn't change the other |
| 12 requests of one visitor at the same moment, 120 times | no session lost |
| 8 starts in a row, sign in right away | 8 times fine |

## Waiting times (seconds)

| | right after a start | later |
|---|---:|---:|
| Sign-in page | 30 to 55 | 0.5 |
| Sign in | 5 to 25 | 5 |
| Customer form, data from the server | 15 to 25 | 1.1 |
| Sales order, data from the server | 10 to 20 | 0.7 |
| First printed invoice | 27 to 40 | 2 to 5 |

With the warm-up switched on (`ACU_WARM_USER`, `ACU_WARM_PASSWORD`), the slow first visits happen before anybody comes: about 2½ minutes after a start.

Memory: 3.5 to 5 GB after a tour through all areas, up to 6.6 GB after a thousand different pages. 8 GB for the site is the right limit.
