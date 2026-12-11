# WadHasabo.RealEstate System Documentation

## 1. Overview & Architecture
**WadHasabo.RealEstate** is a real estate management and listing web application built on **ASP.NET Core (MVC)** using **C#** and **Entity Framework Core** with a **SQL Server** database (`WadHasaboRealEstateDB_New`).

* **Models & Data:** System entities and database managed via `DbContext` and the approved `Migrations` history.
* **Controllers:** Handling user requests, verifying permissions, and connecting operations to data.
* **Views (Razor):** User interfaces and shared templates such as `_PropertyCard.cshtml` and property details pages (with fallback handling for missing images).
* **Configuration:** Configuring services and pipelines in `Program.cs` and `appsettings.json`, with `UseAppHost=false` enabled to run the application via the `.NET` host.

---

## 2. Deployment & Configuration Guide
* **Prerequisites:** Windows OS, Visual Studio 2026 with **.NET SDK 10**, and **SQL Server**.
* **Setup Steps:**
  1. Back up your current project folder and extract the package into a new directory (`bin`, `obj`, and `.vs` folders are excluded and regenerated upon build).
  2. Open `WadHasabo.RealEstate.sln` and verify in `appsettings.json` that the connection string points to the `WadHasaboRealEstateDB_New` database.
  3. Do not create a new `migration` or run `database update` if the database is already up to date.
  4. Run `dotnet restore`, then `dotnet build`, and launch the project.
* **Security & Secrets:**
  * The administrator account is created automatically via the `WADHASABO_ADMIN_EMAIL` and `WADHASABO_ADMIN_PASSWORD` environment variables without storing secrets in the codebase.
  * If `Event ID 3077` or error `0x800711C7` occurs, do not disable Smart App Control; resolve execution through a trusted policy or an authorized development environment.
  * NuGet packages with security warnings must be updated, and features such as video support, full virtual tours, PDF/QR reports, and English interfaces must be completed prior to production.

---

## 3. Database Schema & Relationships

| Table | Purpose | Key Fields |
| :--- | :--- | :--- |
| **`AspNetUsers`** | Users, administrators, and agents | `Id` (PK), `FullName`, `Email`, `PhoneNumber`, `IsActive` |
| **`AspNetRoles`** | Roles and permissions (`Admin`, `Agent`, `User`) | `Id` (PK), `Name` |
| **`PropertyTypes`** | Property categories (residential, commercial, land) | `Id` (PK), `NameAr`, `NameEn` |
| **`Properties`** | Properties listed for sale or rent | `Id` (PK), `Title`, `Price`, `Area`, `Location`, `ListingType`, `Status`, `PropertyTypeId` (FK), `OwnerId` (FK) |
| **`PropertyMedia`** | Property images and media | `Id` (PK), `PropertyId` (FK), `FileUrl`, `MediaType`, `IsPrimary` |
| **`Inquiries`** | Inquiry and viewing requests | `Id` (PK), `PropertyId` (FK), `ClientName`, `ClientPhone`, `Message`, `Status` |

* **Relationships:** Each category contains multiple properties (`1:N`); each property is linked to multiple media items (`1:N`) and multiple inquiries (`1:N`), and is managed by a user (`1:N`), while roles and users share a many-to-many relationship (`N:M`).

---

## 4. Use Cases

| ID | Use Case | Actor | Brief Description |
| :--- | :--- | :--- | :--- |
| **UC-01** | Browse Properties | Visitor | Browse properties via `_PropertyCard` cards with filtering options and click "View Details". |
| **UC-02** | View Property Details | Visitor | Inspect property specifications and images (with a placeholder image when none are available). |
| **UC-03** | Submit Viewing Request | Visitor | Submit contact details and inquiries from the property page to save them in the system. |
| **UC-04** | Log In | Admin | Authenticate permissions via ASP.NET Identity and access the admin dashboard. |
| **UC-05** | Manage Properties & Media | Admin | Add, edit, and delete properties, upload images, and set the primary image. |
| **UC-06** | Track Requests | Admin | Review client inquiries and update the status of each request. |
