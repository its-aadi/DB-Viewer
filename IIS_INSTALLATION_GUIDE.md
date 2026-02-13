# Complete Guide: Installing IIS on Windows 10/11 (Local Machine)

This guide provides step-by-step instructions for installing Internet Information Services (IIS) on your local Windows 10 or Windows 11 machine.

---

## Prerequisites

- **Windows 10** (Pro, Enterprise, or Education edition) OR **Windows 11** (Pro, Enterprise, or Education)
- **Administrator privileges** (you'll need to be an admin to install IIS)
- **Internet connection** (for downloading .NET Hosting Bundle later)

**Note**: Windows Home edition does NOT support IIS. You need Pro, Enterprise, or Education edition.

---

## Step 1: Check Your Windows Edition

Before proceeding, verify you have a compatible Windows edition:

1. Press `Win + R` to open Run dialog
2. Type `winver` and press Enter
3. Check your Windows edition in the popup window

If you see "Windows 10/11 Home", you'll need to upgrade to Pro/Enterprise/Education to use IIS.

---

## Step 2: Open Windows Features

There are multiple ways to open Windows Features. Choose any method:

### Method 1: Using Run Dialog (Fastest)
1. Press `Win + R` (Windows key + R)
2. Type: `optionalfeatures`
3. Press Enter
4. The "Windows Features" window will open

### Method 2: Using Control Panel
1. Press `Win + X` (Windows key + X)
2. Click **"Control Panel"**
3. Click **"Programs"**
4. Click **"Turn Windows features on or off"**

### Method 3: Using Settings (Windows 10/11)
1. Press `Win + I` to open Settings
2. Go to **"Apps"** → **"Optional features"**
3. Click **"More Windows features"** (at the top)
4. The "Windows Features" window will open

---

## Step 3: Enable IIS and Required Features

In the "Windows Features" window:

### 3.1 Enable Main IIS Feature
1. Scroll down and find **"Internet Information Services"**
2. **Check the box** next to it (don't expand it yet)
3. This will enable the basic IIS feature

### 3.2 Expand and Configure IIS Components
1. **Expand** "Internet Information Services" by clicking the `+` or `▶` icon
2. You'll see several sub-items. Expand and check the following:

#### ✅ Web Management Tools
- Expand **"Web Management Tools"**
- Check **"IIS Management Console"** (this is the IIS Manager GUI)
- Expand "IIS Management Console" and ensure all sub-items are checked

#### ✅ World Wide Web Services
- Expand **"World Wide Web Services"**
- Expand **"Application Development Features"**
- Check these items:
  - ✅ **.NET Extensibility 3.5** (if available)
  - ✅ **.NET Extensibility 4.8** (if available)
  - ✅ **ASP.NET 3.5** (if available)
  - ✅ **ASP.NET 4.8** (if available)
  - ✅ **ISAPI Extensions**
  - ✅ **ISAPI Filters**
  - ✅ **Server-Side Includes**

- Expand **"Health and Diagnostics"**
- Check:
  - ✅ **HTTP Logging**
  - ✅ **Request Monitor**
  - ✅ **Tracing**

- Expand **"Performance Features"**
- Check:
  - ✅ **Static Content Compression**
  - ✅ **Dynamic Content Compression**

- Expand **"Security"**
- Check:
  - ✅ **Request Filtering**
  - ✅ **Windows Authentication** ⭐ **IMPORTANT for your app!**
  - ✅ **Basic Authentication** (optional)
  - ✅ **IIS Client Certificate Mapping Authentication** (optional)

- Expand **"Common HTTP Features"**
- Check:
  - ✅ **Default Document**
  - ✅ **Directory Browsing** (optional, for testing)
  - ✅ **HTTP Errors**
  - ✅ **HTTP Redirection**
  - ✅ **Static Content**

### 3.3 Additional Features (Recommended)
- Check **"Windows Process Activation Service"** (usually auto-selected)
- Expand it and check:
  - ✅ **Process Model**
  - ✅ **Configuration APIs**

---

## Step 4: Install IIS

1. After checking all the required features, click **"OK"**
2. Windows will start installing IIS and the selected features
3. You'll see a progress bar - **this may take 5-10 minutes**
4. **Do NOT close the window** during installation
5. When complete, you may be prompted to **restart your computer**
   - If prompted, click **"Restart now"** or restart manually
   - If not prompted, you can continue without restart

---

## Step 5: Verify IIS Installation

After installation (and restart if needed), verify IIS is installed correctly:

### Method 1: Open IIS Manager
1. Press `Win + R`
2. Type: `inetmgr`
3. Press Enter
4. **IIS Manager should open** - if it does, IIS is installed! ✅

### Method 2: Check Services
1. Press `Win + R`
2. Type: `services.msc`
3. Press Enter
4. Look for **"World Wide Web Publishing Service"** (W3SVC)
5. It should be running or set to start automatically

### Method 3: Test Default Website
1. Open a web browser
2. Navigate to: `http://localhost`
3. You should see the **IIS Welcome page** or a default page
4. If you see a page (even if it says "403 Forbidden" or similar), IIS is working! ✅

---

## Step 6: Install .NET 8 Hosting Bundle

Your Blazor application requires the .NET 8 Hosting Bundle to run on IIS.

### 6.1 Download .NET 8 Hosting Bundle
1. Go to: https://dotnet.microsoft.com/download/dotnet/8.0
2. Scroll down to **".NET 8.0 Hosting Bundle"** section
3. Click **"Download .NET 8.0 Hosting Bundle"**
4. The file will be named something like: `dotnet-hosting-8.0.x-win.exe`

### 6.2 Install the Hosting Bundle
1. **Run the downloaded installer** (right-click → Run as Administrator)
2. Follow the installation wizard:
   - Accept the license agreement
   - Click **"Install"**
   - Wait for installation to complete (2-5 minutes)
   - Click **"Close"** when done

### 6.3 Restart IIS
After installing the Hosting Bundle, restart IIS:

1. **Open PowerShell as Administrator:**
   - Press `Win + X`
   - Click **"Windows PowerShell (Admin)"** or **"Terminal (Admin)"**
   - Click **"Yes"** if prompted by UAC

2. **Restart IIS:**
   ```powershell
   iisreset
   ```

3. Wait for the command to complete (you'll see "Internet services successfully restarted")

---

## Step 7: Verify .NET 8 Hosting Bundle Installation

1. Open **IIS Manager** (`Win + R` → `inetmgr`)
2. Click on your **server name** in the left panel (top of the tree)
3. In the center panel, find **"Modules"** and double-click it
4. Look for **"AspNetCoreModuleV2"** in the list
5. If you see it, the Hosting Bundle is installed correctly! ✅

---

## Step 8: Configure Windows Authentication (For Your App)

Since your Database Viewer app uses Windows Authentication, ensure it's enabled:

1. Open **IIS Manager** (`Win + R` → `inetmgr`)
2. Click on your **server name** in the left panel
3. In the center panel, double-click **"Authentication"**
4. You should see **"Windows Authentication"** in the list
5. If it shows **"Disabled"**:
   - Right-click **"Windows Authentication"**
   - Click **"Enable"**
6. Right-click **"Anonymous Authentication"**
   - Click **"Disable"** (if enabled)

---

## Troubleshooting

### Issue: "Windows Features" window is blank or won't open

**Solutions:**
- Run as Administrator: Right-click Command Prompt → Run as Administrator, then type `optionalfeatures`
- Check Windows Update: Ensure Windows is up to date
- Run System File Checker: Open PowerShell as Admin, run `sfc /scannow`

### Issue: IIS Manager won't open after installation

**Solutions:**
- Restart your computer
- Check if IIS service is running: `services.msc` → Look for "World Wide Web Publishing Service"
- Reinstall IIS: Uncheck IIS in Windows Features, restart, then re-enable it

### Issue: Can't access http://localhost

**Solutions:**
- Check if IIS service is running (see above)
- Check Windows Firewall: Allow IIS through firewall
- Try `http://127.0.0.1` instead of `http://localhost`
- Check if port 80 is in use: Open PowerShell as Admin, run `netstat -ano | findstr :80`

### Issue: Windows Authentication not available

**Solutions:**
- Ensure "Windows Authentication" is checked in Windows Features
- Go back to Windows Features → IIS → World Wide Web Services → Security → Check "Windows Authentication"
- Restart your computer after enabling

### Issue: .NET 8 Hosting Bundle installation fails

**Solutions:**
- Ensure you're running the installer as Administrator
- Check if .NET 8 Runtime is already installed (it should be included in Hosting Bundle)
- Download the Hosting Bundle again (file might be corrupted)
- Check Windows Event Viewer for detailed error messages

### Issue: Port 80 is already in use

**Solutions:**
- Find what's using port 80:
  ```powershell
  netstat -ano | findstr :80
  ```
- Common culprits: Skype, other web servers, SQL Server Reporting Services
- Stop the service using port 80, or configure IIS to use a different port (like 8080)

---

## Quick Verification Checklist

After installation, verify everything is set up correctly:

- [ ] IIS Manager opens (`Win + R` → `inetmgr`)
- [ ] Can access `http://localhost` in browser
- [ ] Windows Authentication is enabled in IIS Manager
- [ ] .NET 8 Hosting Bundle is installed (check Modules in IIS Manager)
- [ ] IIS service is running (check Services)
- [ ] No errors in IIS Manager

---

## Next Steps

Once IIS is installed and configured:

1. **Publish your application:**
   ```powershell
   cd "D:\Learning\DB Viewer"
   dotnet publish -c Release -o ./publish
   ```

2. **Deploy to IIS:**
   - Open IIS Manager
   - Create a new Application Pool
   - Create a new Website pointing to your `publish` folder
   - Enable Windows Authentication, disable Anonymous
   - Access your app at `http://localhost`

3. **See the deployment guide** (if available) for detailed deployment steps.

---

## Additional Resources

- **Microsoft IIS Documentation**: https://learn.microsoft.com/en-us/iis/
- **.NET 8 Hosting Bundle**: https://dotnet.microsoft.com/download/dotnet/8.0
- **ASP.NET Core on IIS**: https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/iis/

---

## Summary

You've successfully installed:
- ✅ Internet Information Services (IIS)
- ✅ IIS Management Console
- ✅ Windows Authentication
- ✅ .NET 8 Hosting Bundle
- ✅ All required IIS features for ASP.NET Core

Your local machine is now ready to host your Database Viewer application with Windows Authentication! 🎉


