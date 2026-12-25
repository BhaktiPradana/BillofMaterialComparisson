# Bill of Materials (BOM) Comparison System

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Razor%20Pages%20%26%20API-512BD4?style=flat-square)
![ClosedXML](https://img.shields.io/badge/Excel-ClosedXML-217346?style=flat-square)

A high-precision **Engineering Bill of Materials (BOM) Comparison** web application built with ASP.NET Core 9. Automates multi-level BOM flattening, Excel workbook validation, delta detection, and structured comparison reporting for manufacturing and NPI engineering teams.

## Key Features

- **Multi-Format Excel Processing:** Parses and previews complex BOM spreadsheets directly using `ClosedXML`.
- **Automated BOM Flattening & Grouping:** Normalizes component hierarchies (`FlattenedComponent`, `BomGroup`) for accurate cross-revision matching.
- **Granular Delta Detection:** Identifies added, removed, modified quantity, reference designator, and attribute changes (`ComparisonStatuses`).
- **Pre-Comparison Validation:** Surfaces structural and formatting errors (`BomValidationError`) before analysis runs.
- **Structured Logging:** Production-grade request and diagnostic logging via `Serilog`.

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Backend** | ASP.NET Core 9.0 (Razor Pages & Web API) |
| **Excel Engine** | ClosedXML |
| **Serialization** | Newtonsoft.Json |
| **Logging** | Serilog (File Sink) |
| **Frontend** | Razor Pages, Bootstrap, JavaScript |

## Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### Run Locally

```bash
dotnet restore
dotnet run
```

Navigate to `https://localhost:5001` to upload and compare BOM workbooks.

## Author

**Bhakti Pradana** — Full-Stack Software Engineer
