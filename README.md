# KUPer2

KUPer2 is a Windows desktop application (.NET 10, WinForms) that fetches commits from the Azure DevOps REST API, processes them into a structured activity report (_Rejestr Utworów Autorskich_ / KUP register), and exports the result to PDF or Excel.

---

## Requirements

- Windows (DPAPI is used to encrypt the PAT)
- .NET 10 runtime (or use the self-contained publish — no runtime required)

---

## How it works

1. **Fetch** — for each configured repository the app calls the Azure DevOps REST API (v7.1) using every email alias in the list, optionally scoped to specific branches. Commits are paginated in batches of 1 000 and deduplicated by commit ID.
2. **Filter** — commits whose author date falls outside the selected month are discarded. File changes of type `merge` or `delete` (unless _Include deleted files_ is checked) are skipped, as are files whose extension is on the excluded-extensions list.
3. **Map** — each remaining file change is classified into an **activity type** (see [Activity types](#activity-types)) and a **work type** (`New` for additions, `Existing` for edits/renames).
4. **Deduplicate rows** — rows that share the same repository, file path, calendar day, and commit message are collapsed into one. This eliminates phantom duplicates introduced by rebasing or cherry-picking.
5. **Sort** — rows are sorted alphabetically by project, then chronologically by date, and assigned sequential _Lp._ numbers.
6. **Export** — the resulting table is rendered as an A4-landscape PDF (QuestPDF) or an XLSX workbook (ClosedXML), grouped by repository, with a report header and a signature footer.

---

## Main window

| Field / Control           | Description                                                                                                                                       |
| ------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Organization**          | Azure DevOps organization name (e.g. `myorg`)                                                                                                     |
| **Project**               | Azure DevOps project name                                                                                                                         |
| **Repositories**          | Newline- or semicolon-separated list of repository names to query                                                                                 |
| **Email aliases**         | Semicolon-separated list of Git author e-mail addresses that belong to the employee                                                               |
| **Branches**              | Semicolon-separated branch names. When non-empty, only commits reachable from these branches are fetched. Leave blank to fetch from all branches. |
| **Year / Month**          | Reporting period. The last-used values are remembered between sessions.                                                                           |
| **Include deleted files** | When checked, file changes of type `delete` are included in the report.                                                                           |
| **Signature date**        | Date printed in the signature footer of the exported document.                                                                                    |
| **Generate**              | Fetches commits and populates the preview grid.                                                                                                   |
| **Export PDF**            | Saves the current rows as a PDF file.                                                                                                             |
| **Export Excel**          | Saves the current rows as an XLSX file.                                                                                                           |

---

## Activity types

Each file change is assigned one of the following activity types:

| Type              | How it is determined                                                                                                                                                        |
| ----------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `AutomationTests` | File name matches a test pattern: `*Test.cs`, `*Tests.cs`, `*.spec.ts/js`, `*.test.ts/js`, `*_test.go`                                                                      |
| `Programming`     | Extension is in the extension mapping with value `Programming` (default: `.cs`, `.ts`, `.js`, `.py`, `.go`, `.rs`, `.java`, `.html`, `.scss`, `.csproj`, `.yaml`, and more) |
| `Documentation`   | Extension mapped to `Documentation` (default: `.md`, `.txt`, `.docx`, `.rst`, `.adoc`)                                                                                      |
| `Other`           | Extension not found in the mapping                                                                                                                                          |

Test-file patterns are checked **before** the extension map, so a file like `UserTests.cs` is always classified as `AutomationTests` regardless of the `.cs` mapping.

---

## Work types

| Type       | Git change types |
| ---------- | ---------------- |
| `New`      | `add`            |
| `Existing` | `edit`, `rename` |

---

## Output file name template

The name of the exported file is fully configurable. Open **Settings** and fill in the **Szablon nazwy pliku** field.

### Available variables

| Variable             | Resolves to                                            |
| -------------------- | ------------------------------------------------------ |
| `{EmployeeName}`     | Full employee name with spaces replaced by `_`         |
| `{FirstName}`        | First word of the employee name                        |
| `{LastName}`         | Everything after the first space in the employee name  |
| `{ManagerName}`      | Full manager name with spaces replaced by `_`          |
| `{ManagerFirstName}` | First word of the manager name                         |
| `{ManagerLastName}`  | Everything after the first space in the manager name   |
| `{Year}`             | 4-digit year selected in the main window (e.g. `2026`) |
| `{Month}`            | Zero-padded 2-digit month (e.g. `03`)                  |

> The file extension (`.pdf` or `.xlsx`) is appended automatically — do **not** include it in the template.

### Examples

| Template                                         | Result (employee: _Wojciech Błędowski_, 2026-02) |
| ------------------------------------------------ | ------------------------------------------------ |
| `rejestr_{EmployeeName}_{Year}_{Month}`          | `rejestr_Wojciech_Błędowski_2026_02.pdf`         |
| `RaportKUP_{Year}-{Month}_{LastName}{FirstName}` | `RaportKUP_2026-02_BłędowskiWojciech.pdf`        |
| `KUP_{Year}_{Month}_{LastName}`                  | `KUP_2026_02_Błędowski.pdf`                      |

### Default template

```
rejestr_{EmployeeName}_{Year}_{Month}
```

If the field is left blank, this default is used automatically.

---

## Settings

Open the **Settings** dialog from the main window.

| Field                 | Description                                                                                                                                                                       |
| --------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Pracownik             | Full employee name used in report headers and file name variables                                                                                                                 |
| Przełożony            | Manager name used in report headers and file name variables                                                                                                                       |
| Data umowy o pracę    | Contract date printed in the report (`dd.MM.yyyy`)                                                                                                                                |
| Personal Access Token | Azure DevOps PAT — stored DPAPI-encrypted, never written in plain text. Requires the **Code (Read)** scope.                                                                       |
| Wyklucz rozszerzenia  | Semicolon-separated list of file extensions to ignore (e.g. `.zip;.png`). Changes take effect on the next Generate.                                                               |
| Szablon nazwy pliku   | File name template — see [Output file name template](#output-file-name-template)                                                                                                  |
| Mapowanie rozszerzeń  | Maps file extensions (including the leading dot, case-insensitive) to activity types (`Programming`, `Documentation`, `AutomationTests`, `Other`). Rows can be added and deleted. |

### Default excluded extensions

`.png` `.jpg` `.jpeg` `.gif` `.bmp` `.ico` `.svg` `.zip` `.tar` `.gz` `.7z` `.dll` `.exe` `.pdb` `.lock` `.sum` `.json` `.sln`

---

## Configuration & logs

| Location                                 | Description                                     |
| ---------------------------------------- | ----------------------------------------------- |
| `%APPDATA%\KUPer2\config.json`           | All settings, including the DPAPI-encrypted PAT |
| `%APPDATA%\KUPer2\logs\kuper-<date>.log` | Daily rolling log file (last 30 days kept)      |

---

## Building & publishing

```powershell
# Debug build
dotnet build src/KUPer2/KUPer2.csproj --configuration Debug

# Run tests
dotnet test tests/KUPer2.Tests/KUPer2.Tests.csproj --configuration Debug

# Self-contained single-file (~170 MB, no runtime required)
dotnet publish src/KUPer2/KUPer2.csproj --configuration Release -r win-x64 --self-contained true --output publish

# Framework-dependent single-file (~3 MB, needs .NET 10)
dotnet publish src/KUPer2/KUPer2.csproj --configuration Release --runtime win-x64 --no-self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --output publish-fd
```

---

## Dependencies

| Package                                                   | Purpose                            |
| --------------------------------------------------------- | ---------------------------------- |
| [QuestPDF](https://www.questpdf.com/) (Community licence) | PDF generation                     |
| [ClosedXML](https://github.com/ClosedXML/ClosedXML)       | Excel (XLSX) generation            |
| [Serilog](https://serilog.net/) + `Serilog.Sinks.File`    | Structured logging to rolling file |
