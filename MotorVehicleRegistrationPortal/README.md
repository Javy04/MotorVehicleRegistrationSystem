# Motor Vehicle Registration System (MVRS)

An ASP.NET Web Forms portal and SOAP Web Services solution that enables vehicle owners to link registered vehicles to their online profile and renew motor vehicle registrations (6-month or 1-year terms) after real-time Insurance and Fitness verification.

- **GitHub Repository:** `https://github.com/Javy04/MotorVehicleRegistrationSystem.git`
- **Tech Stack:** ASP.NET Web Forms (.NET Framework 4.7.2+), C#, ASMX SOAP Web Services, SQL Server Express LocalDB (`(LocalDB)\MSSQLLocalDB`), Bootstrap 5

---

## Project Structure

    MotorVehicleRegistrationSystem/
    └── MotorVehicleRegistrationPortal/
        ├── README.md
        ├── MotorVehicleRegistrationPortal.slnx
        └── MotorVehicleRegistrationPortal/
            ├── App_Data/                       # LocalDB .mdf/.ldf files (created locally; gitignored)
            ├── Database/
            │   └── MVRS_MasterSetup.sql        # Schema DDL (6 tables) and seeded test records
            ├── Services/
            │   ├── FitnessService.asmx         # SOAP endpoint verifying Certificate of Fitness
            │   ├── InsuranceService.asmx       # SOAP endpoint verifying Motor Vehicle Insurance
            │   └── VehicleVerificationService.cs # SOAP proxy orchestration client
            ├── Web References/                 # InsuranceServiceRef & FitnessServiceRef
            ├── Login.aspx                      # User authentication & session management
            ├── MyVehicles.aspx                 # Dashboard listing vehicles linked to the user
            ├── LinkVehicle.aspx                # Vehicle linking by license plate & chassis number
            ├── RenewVehicle.aspx               # 6-month / 1-year renewal with live SOAP checks
            ├── Error.aspx                      # Safe custom error page (403, 404, 500)
            └── Web.config                      # Connection strings, customErrors, SOAP client bindings

---

## Prerequisites

- **Visual Studio 2022** with the **ASP.NET and web development** workload installed
- **SQL Server Express LocalDB** (included with Visual Studio data tools)
- **.NET Framework 4.7.2** (or newer) Developer Pack

---

## Local Setup & Deployment Instructions

1. **Clone the Repository Outside OneDrive**
   - Clone `https://github.com/Javy04/MotorVehicleRegistrationSystem.git` into a standard local path (e.g., `C:\Users\<YourName>\source\repos\MotorVehicleRegistrationSystem`) to prevent cloud-sync file locks on LocalDB files.
   - Open `MotorVehicleRegistrationPortal\MotorVehicleRegistrationPortal.slnx` in Visual Studio.

2. **Create the Physical `App_Data` Folder & Local Database**
   - In **Solution Explorer**, right-click the **`MotorVehicleRegistrationPortal`** project node > **Open Folder in File Explorer**.
   - Create a physical folder named **`App_Data`** alongside `Web.config`, `Services`, and `Database` (Git does not track empty folders).
   - Open **View** > **SQL Server Object Explorer**, expand **`(localdb)\MSSQLLocalDB`**, right-click **Databases** > **New Query** (targeting `master`), and run:

         CREATE DATABASE MotorVehicleRegistrationDB
         ON PRIMARY (
             NAME = MotorVehicleRegistrationDB,
             FILENAME = N'<FULL_PATH_TO_PROJECT>\App_Data\MotorVehicleRegistrationDB.mdf'
         )
         LOG ON (
             NAME = MotorVehicleRegistrationDB_log,
             FILENAME = N'<FULL_PATH_TO_PROJECT>\App_Data\MotorVehicleRegistrationDB_log.ldf'
         );

   - Click **Refresh** in **SQL Server Object Explorer** to confirm **`MotorVehicleRegistrationDB`** appears under **Databases**. *(Note: `.mdf` and `.ldf` files are excluded via `.gitignore`.)*

3. **Create Tables & Seed Test Data**
   - In **SQL Server Object Explorer**, right-click **`MotorVehicleRegistrationDB`** > **New Query**.
   - Open **`Database\MVRS_MasterSetup.sql`**, copy its entire contents, paste into the query editor, and execute (**Ctrl + Shift + E**).
   - Refresh **Tables** under `MotorVehicleRegistrationDB` and confirm all 6 tables exist: `Users`, `Vehicles`, `UserVehicles`, `RegistrationRenewals`, `InsurancePolicies`, and `FitnessCertificates`.

4. **Configure IIS Express HTTPS Port & Run**
   - Right-click **`MotorVehicleRegistrationPortal`** > **Properties** > **Web** and ensure **Project Url** is set to **`https://localhost:44364/`** (click **Create Virtual Directory** if prompted).
   - Right-click the **Solution** > **Restore NuGet Packages**, then click **Build** > **Rebuild Solution** (**Ctrl + Shift + B**).
   - Right-click **`Default.aspx`** > **Set As Start Page** and press **F5**.

---

## SOAP Web Service Endpoints

The renewal workflow (`RenewVehicle.aspx`) consumes two local ASMX SOAP endpoints via `VehicleVerificationService.cs`:

- **Insurance Verification Service:** `https://localhost:44364/Services/InsuranceService.asmx` (`VerifyInsurance`)
- **Fitness Verification Service:** `https://localhost:44364/Services/FitnessService.asmx` (`VerifyFitness`)

*(If the IIS Express port ever changes on a machine, update both Web References under **Web References** in Solution Explorer to match the active localhost port.)*

---

## Seeded Test Accounts & Verification Scenarios

| Username | Password | Plate No. | Chassis No. | Insurance Status | Fitness Status | Expected Renewal Outcome |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `jdoe` | `Pass123!` | `PJ1042` | `CHS9001001` | Valid (`INS-2026-1001`) | Valid (`FIT-2026-5001`) | **Allowed** — Extends registration expiry by 6 or 12 months |
| `jdoe` | `Pass123!` | `PK2218` | `CHS9001002` | Expired (`INS-2025-1002`) | Valid (`FIT-2026-5002`) | **Blocked** — Displays expired insurance error |
| `kmorgan` | `Pass123!` | `PM3390` | `CHS9001003` | Valid (`INS-2026-1003`) | Expired (`FIT-2025-5003`) | **Blocked** — Displays expired fitness error |

---

## Troubleshooting

- **Database creation fails (`Operating system error 3`):** Verify that the physical `App_Data` folder was created inside `MotorVehicleRegistrationPortal\MotorVehicleRegistrationPortal\` before running the `CREATE DATABASE` script, and confirm there are no angle brackets `< >` left in the file path.
- **Resetting test data:** To restore initial expiry dates and clear test renewal records, re-run `Database\MVRS_MasterSetup.sql` against `MotorVehicleRegistrationDB`.

---

## Team Contributions

| Role | Assigned Responsibilities |
| :--- | :--- |
| **Javone-Anthony Gordon - 2206126** | Shared Master Page & Bootstrap UI shell, user login/authentication flow, linked vehicles dashboard, vehicle linking workflow, mobile site functionality, BRD Functional Requirements |
| **Kemone Laws - 2109446** | 6-month / 1-year registration renewal engine, SOAP client integration, validation & blocking rules, portal-wide error handling, BRD Non-Functional Requirements |
| **Karundi Edwards - 2405324** | 3NF database design, `MVRS_MasterSetup.sql` DDL & test data seeding, `InsuranceService.asmx` & `FitnessService.asmx` SOAP web services, ERD |
| **Camreece Thompson - 2202901** | Solution service references & HTTPS configuration, XML code documentation, end-to-end fresh-clone deployment verification, `README.md`, BRD & Solution Design Document |