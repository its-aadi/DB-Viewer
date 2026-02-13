# Database Viewer - Complete Documentation

A professional .NET 8 Blazor Server application for viewing and managing database data with Windows Authentication, advanced filtering, sorting, and image preview capabilities.

## Table of Contents

1. [Features](#features)
2. [Prerequisites](#prerequisites)
3. [Installation & Setup](#installation--setup)
4. [Running the Application](#running-the-application)
5. [Windows Authentication Setup](#windows-authentication-setup)
6. [Usage Guide](#usage-guide)
7. [Connection String Examples](#connection-string-examples)
8. [Troubleshooting](#troubleshooting)
9. [Architecture](#architecture)
10. [Technologies Used](#technologies-used)

---

## Features

### Core Functionality
- **Multi-Database Support**: Connect to SQL Server and PostgreSQL databases
- **Table Browsing**: View all tables in the connected database
- **Data Grid**: Professional data grid with advanced features
- **Image Preview**: View and download images stored in database columns
- **Windows Authentication**: Secure login using Windows credentials

### Data Management Features
- **Sorting**: Click column headers to sort ascending/descending
- **Filtering**: Filter data by any column with text search
- **Pagination**: Navigate through large datasets with configurable page sizes (10, 25, 50, 100)
- **Column Management**: Hide/show columns dynamically
- **Share View**: Copy current view URL with filters and sorting applied

### User Interface
- **Modern Design**: Clean, professional interface with smooth animations
- **Responsive Layout**: Works on different screen sizes
- **Loading States**: Full-screen loader with greyscale overlay during operations
- **Toast Notifications**: User-friendly success/error messages

---

## Prerequisites

- **.NET 8 SDK** or later
- **Windows OS** (for Windows Authentication)
- **SQL Server** or **PostgreSQL** database
- **Visual Studio 2022** or **VS Code** (optional, for development)

### Verify .NET Installation
```powershell
dotnet --version
```
Should show version 8.0 or higher.

---

## Installation & Setup

### 1. Clone or Navigate to Project Directory

```powershell
cd "D:\Viewing Image"
```

### 2. Restore NuGet Packages

```powershell
dotnet restore
```

This will download all required packages including:
- `Microsoft.Data.SqlClient` (SQL Server)
- `Npgsql` (PostgreSQL)
- `Microsoft.AspNetCore.Authentication.Negotiate` (Windows Authentication)

### 3. Build the Application

```powershell
dotnet build
```

This verifies that everything compiles correctly.

---

## Running the Application

### Quick Start

```powershell
dotnet run
```

### Development Mode (with Hot Reload)

```powershell
dotnet watch run
```

The application will automatically restart when you make code changes.

### Access the Application

After running, you'll see output like:
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5000
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: https://localhost:5001
```

Open your web browser and navigate to:
- **HTTP**: `http://localhost:5000`
- **HTTPS**: `https://localhost:5001`

**Note**: If you see a security warning for HTTPS, click "Advanced" and "Proceed to localhost" (this is normal for local development).

### Stopping the Application

Press `Ctrl + C` in the terminal to stop the application.

---

## Windows Authentication Setup

### Overview

The application uses Windows Authentication (Negotiate/Kerberos) to secure access. Users must authenticate with their Windows credentials before accessing the database viewer.

### Configuration

#### 1. Project Configuration

The following has been configured:

- **Package**: `Microsoft.AspNetCore.Authentication.Negotiate` (already added)
- **Program.cs**: Windows Authentication middleware configured
- **Launch Settings**: `Properties/launchSettings.json` with Windows Authentication enabled

#### 2. Development Environment

**For IIS Express (Visual Studio)**:
- Windows Authentication is automatically enabled via `launchSettings.json`
- IIS Express will use your Windows credentials automatically

**For Kestrel (dotnet run)**:
- Windows Authentication works automatically on Windows
- The browser will prompt for credentials if needed

#### 3. IIS Production Deployment

If deploying to IIS, follow these steps:

1. **Enable Windows Authentication in IIS:**
   - Open IIS Manager
   - Select your application
   - Go to **Authentication**
   - Enable **"Windows Authentication"**
   - Disable **"Anonymous Authentication"**

2. **Update web.config** (if using IIS):
   ```xml
   <system.webServer>
     <security>
       <authentication>
         <anonymousAuthentication enabled="false" />
         <windowsAuthentication enabled="true" />
       </authentication>
     </security>
   </system.webServer>
   ```

### How Authentication Works

1. **Login Page** (`/login`):
   - Users are automatically redirected here if not authenticated
   - Browser prompts for Windows credentials (or uses current user)
   - Shows authentication status and user information

2. **Protected Routes**:
   - All routes except `/login` require authentication
   - Unauthenticated users are automatically redirected to `/login`
   - Main page (`/`) requires `[Authorize]` attribute

3. **User Display**:
   - Authenticated user's Windows username is displayed in the header
   - Logout functionality available (redirects to login)

### Testing Authentication

1. Run the application: `dotnet run`
2. You should be redirected to `/login` if not authenticated
3. Browser will prompt for Windows credentials (or use current user)
4. After authentication, you'll see your username in the header
5. You can now access the database viewer

---

## Usage Guide

### 1. Login

When you first access the application:
- You'll be redirected to the login page
- Enter your Windows credentials (or they'll be used automatically)
- After successful authentication, you'll be redirected to the main application

### 2. Connect to Database

1. **Click "Connect to Database"** on the landing page
2. **Select Database Type**: Choose SQL Server or PostgreSQL
3. **Enter Connection Details**:
   - **Server/Host**: Database server address
   - **Database**: Database name
   - **Port**: (Optional, defaults apply)
   - **User ID**: (Optional for Windows Auth)
   - **Password**: (Optional for Windows Auth)
   - **Trust Server Certificate**: Enable for local development
4. **Test Connection** (Optional): Verify connection before connecting
5. **Click "Connect"**

### 3. Select a Table

After successful connection:
- You'll see a list of all available tables
- Click on any table name to view its data
- Use "Back to Tables" to return to the table list

### 4. View and Manage Data

#### Toolbar Features

The toolbar provides quick access to:

- **Grid**: Toggle grid view (currently active)
- **Filter**: Toggle filter panel (shows green badge when active)
- **Sort**: Toggle sort panel (shows green badge when active)
- **Share View**: Copy current view URL to clipboard
- **Hide Fields**: Manage visible columns

#### Filtering Data

1. Click the **Filter** button in the toolbar
2. Filter panel appears below the toolbar
3. Select a column from the dropdown
4. Enter filter value in the text box
5. Click **"Apply Filter"** - panel closes automatically
6. Filter button shows green badge when active
7. Click **"Clear"** to remove filter

#### Sorting Data

1. Click the **Sort** button in the toolbar
2. Sort panel appears below the toolbar
3. Select a column from the dropdown
4. Choose sort direction (Ascending/Descending)
5. Click **"Apply Sort"** - panel closes automatically
6. Sort button shows green badge when active
7. You can also click column headers directly to sort

#### Hide/Show Columns

1. Click the **Hide Fields** button in the toolbar
2. Modal opens with two sections:
   - **Displayed Fields** (left): Currently visible columns
   - **Hidden Fields** (right): Currently hidden columns
3. Click a field in "Displayed Fields" to hide it
4. Click a field in "Hidden Fields" to show it
5. Click **"Show All"** to restore all columns
6. Click **"Done"** to close the modal

#### Pagination

- Use pagination controls at the bottom to navigate pages
- Change page size: 10, 25, 50, or 100 records per page
- Shows current page range and total records

#### Image Preview

- Binary/image columns are automatically detected
- Click on image cells to view full-screen
- Download images using the download button
- Press ESC or click close to exit preview

### 5. Change Connection

1. Click **"Back to Tables"** (if viewing a table)
2. Click **"Change Connection"**
3. Enter new connection details
4. Connect to the new database

---

## Connection String Examples

### SQL Server with Windows Authentication
```
Server=localhost;Database=MyDatabase;Integrated Security=True;TrustServerCertificate=True;
```

### SQL Server with SQL Authentication
```
Server=localhost;Database=MyDatabase;User Id=sa;Password=YourPassword;TrustServerCertificate=True;
```

### SQL Server with Specific Instance
```
Server=localhost\SQLEXPRESS;Database=MyDatabase;User Id=user;Password=pass;TrustServerCertificate=True;
```

### PostgreSQL
```
Host=localhost;Port=5432;Database=mydb;Username=postgres;Password=password;
```

### Connection String Builder (In Application)

The application provides a form-based connection builder that supports:
- Server/Host name
- Database name
- Port (optional)
- User ID (optional)
- Password (optional)
- Trust Server Certificate (for SQL Server)
- Timeout settings
- Encryption settings

---

## Troubleshooting

### Build Errors

**Issue**: Build fails with package errors
```powershell
# Solution: Restore packages
dotnet restore
dotnet build
```

**Issue**: Missing .NET 8 SDK
```powershell
# Check version
dotnet --version
# Should show 8.0.x or higher
# Download from: https://dotnet.microsoft.com/download
```

### Port Already in Use

**Issue**: Port 5000 or 5001 is already in use

**Solution**: Specify a different port
```powershell
dotnet run --urls "http://localhost:5002"
```

### Connection String Issues

**Issue**: Cannot connect to database

**Solutions**:
- Verify SQL Server/PostgreSQL is running
- Check connection string format
- For local SQL Server with Windows Auth:
  ```
  Server=localhost;Database=YourDB;Integrated Security=True;TrustServerCertificate=True;
  ```
- Verify firewall settings allow connections
- Check if SQL Server allows remote connections

### Windows Authentication Issues

**Issue**: Authentication not working

**Solutions**:
- Ensure Windows Authentication is enabled in IIS/IIS Express
- Check `Properties/launchSettings.json` has `windowsAuthentication: true`
- Verify `anonymousAuthentication: false`
- For IIS: Enable Windows Authentication in IIS Manager
- Check browser security settings (site may need to be in trusted zone)

**Issue**: 401 Unauthorized errors

**Solutions**:
- Verify anonymous authentication is disabled
- Check that Windows Authentication is enabled
- Ensure user has proper permissions

**Issue**: Browser prompts repeatedly

**Solutions**:
- Add site to Internet Explorer trusted sites (affects Edge)
- Check browser security settings
- Verify Windows Authentication is properly configured

### Runtime Errors

**Issue**: Application crashes on startup

**Solutions**:
```powershell
# Clean and rebuild
dotnet clean
dotnet restore
dotnet build
dotnet run
```

**Issue**: Database operations fail

**Solutions**:
- Verify database connection string is correct
- Check database server is accessible
- Verify user has proper database permissions
- Check database service is running

### Performance Issues

**Issue**: Slow loading with large datasets

**Solutions**:
- Use pagination (reduce page size)
- Apply filters to limit results
- Ensure database indexes are properly set up
- Consider adding WHERE clauses in your queries

---

## Architecture

### Generic Database Service

The application uses a provider pattern for database abstraction:

- **IDatabaseProvider**: Interface defining database-specific operations
- **SqlServerProvider**: SQL Server implementation
- **PostgreSQLProvider**: PostgreSQL implementation
- **DatabaseProviderFactory**: Factory to create appropriate provider
- **DatabaseService**: Generic service using providers

This architecture makes it easy to add support for additional database types.

### Component Structure

- **Pages/Index.razor**: Main application page with data grid
- **Pages/Login.razor**: Windows Authentication login page
- **Shared/MainLayout.razor**: Application layout with user info
- **Services/DatabaseService.cs**: Generic database operations
- **Services/CustomAuthenticationStateProvider.cs**: Windows Auth state provider

### Security

- Windows Authentication for user access
- Connection strings stored in memory only (not persisted)
- SQL injection prevention through parameterized queries
- Input sanitization for table/column names

---

## Technologies Used

- **.NET 8**: Latest .NET framework
- **Blazor Server**: Server-side Blazor for real-time UI
- **Microsoft.Data.SqlClient**: SQL Server connectivity
- **Npgsql**: PostgreSQL connectivity
- **Microsoft.AspNetCore.Authentication.Negotiate**: Windows Authentication
- **Bootstrap 5.3**: UI framework
- **Custom CSS**: Modern, responsive styling

---

## Quick Reference Commands

```powershell
# Restore packages
dotnet restore

# Build project
dotnet build

# Run application
dotnet run

# Run with hot reload (development)
dotnet watch run

# Clean build artifacts
dotnet clean

# Run on specific port
dotnet run --urls "http://localhost:5002"
```

---

## Security Notes

- This application is designed for **internal/enterprise use**
- Connection strings are **stored in memory only** and not persisted
- Windows Authentication provides **enterprise-grade security**
- For production deployments, consider:
  - HTTPS/SSL certificates
  - Additional authorization policies
  - Audit logging
  - Connection string encryption
  - Network security measures

---

## Support

For issues or questions:
1. Check the Troubleshooting section above
2. Review application logs in the console
3. Check browser developer console for client-side errors
4. Verify all prerequisites are installed correctly

---

## License

This is a development/internal use application. Ensure compliance with your organization's policies regarding database access and data viewing.
