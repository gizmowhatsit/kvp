# KVP
A simple and local key-value-pair CLI app for use with services like n8n

```
Usage:
  kvp get <key> [--db <database>]
  kvp set <key> <value> [--db <database>]
  kvp delete <key> [--db <database>]
  kvp help

Options:
  --db, -d <database>  Specify database file (default: kvp.db)

Exit codes:
  0 - Success
  1 - Database file not found (for read operations)
  2 - Permission denied
  3 - I/O error or invalid file content
  4 - Invalid command or arguments

Examples:
  kvp set name John
  kvp get name
  kvp delete name
  kvp set age 30 --db users.db
  kvp get age -d users.db
```