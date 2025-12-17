# Deploying with ngrok - Step by Step Guide

## Prerequisites
1. Install ngrok: https://ngrok.com/download
2. Sign up for a free ngrok account: https://dashboard.ngrok.com/signup
3. Get your authtoken from: https://dashboard.ngrok.com/get-started/your-authtoken

## Step 1: Install and Configure ngrok

1. **Download ngrok** and extract it to a folder (e.g., `C:\ngrok\`)

2. **Authenticate ngrok** (run this once):
   ```powershell
   ngrok config add-authtoken YOUR_AUTHTOKEN_HERE
   ```
   Replace `YOUR_AUTHTOKEN_HERE` with your actual authtoken from ngrok dashboard.

## Step 2: Start the Backend (.NET Helper)

1. **Open a PowerShell terminal** and navigate to the backend folder:
   ```powershell
   cd "D:\Whizz Marketing Project\Printer\printer-helper-dotnet"
   ```

2. **Start the .NET backend**:
   ```powershell
   dotnet run --launch-profile http
   ```
   Keep this terminal open - the backend should be running on `http://localhost:5056`

## Step 3: Configure ngrok for Multiple Tunnels (IMPORTANT for Free Plan)

**The free ngrok plan only allows 1 simultaneous session, so we need to run both tunnels from one agent.**

1. **Create ngrok config file**:
   - Open PowerShell and run:
     ```powershell
     notepad $env:APPDATA\ngrok\ngrok.yml
     ```
   - Or manually create file at: `C:\Users\YOUR_USERNAME\AppData\Roaming\ngrok\ngrok.yml`

2. **Add this configuration** (replace `YOUR_AUTHTOKEN_HERE` with your actual authtoken):
   ```yaml
   version: "2"
   authtoken: YOUR_AUTHTOKEN_HERE
   tunnels:
     backend:
       addr: 5056
       proto: http
     frontend:
       addr: 3003
       proto: http
   ```

3. **Save the file**

## Step 4: Start ngrok for Both Tunnels

1. **Open a NEW PowerShell terminal** (keep the backend running)

2. **Start both ngrok tunnels at once**:
   ```powershell
   ngrok start --all
   ```

3. **Copy BOTH HTTPS URLs** that ngrok shows:
   - Backend URL (looks like `https://abc123.ngrok-free.app`)
   - Frontend URL (looks like `https://xyz789.ngrok-free.app`)

## Step 5: Start the Frontend (Next.js)

1. **Open a NEW PowerShell terminal**

2. **Navigate to frontend folder**:
   ```powershell
   cd "D:\Whizz Marketing Project\Printer\printer-app"
   ```

3. **Update the .env.local file** with your ngrok backend URL:
   - Open `printer-app/.env.local`
   - Replace the URL with your ngrok backend URL:
     ```
     NEXT_PUBLIC_API_URL=https://abc123.ngrok-free.app
     ```
   - Replace `abc123.ngrok-free.app` with YOUR actual ngrok URL

4. **Start the Next.js frontend**:
   ```powershell
   npm run dev -- -p 3003
   ```
   Keep this terminal open - frontend should be running on `http://localhost:3003`

## Step 6: Update Frontend to Use ngrok Backend URL

1. **Open `printer-app/.env.local`** again

2. **Make sure it has your backend ngrok URL**:
   ```
   NEXT_PUBLIC_API_URL=https://abc123.ngrok-free.app
   ```
   (Use the BACKEND ngrok URL, not the frontend one)

3. **Restart the Next.js frontend**:
   - Stop it (Ctrl+C in the frontend terminal)
   - Start it again:
     ```powershell
     npm run dev -- -p 3003
     ```

## Step 7: Access Your App

1. **Open your browser** and go to your **FRONTEND ngrok URL**:
   - Example: `https://xyz789.ngrok-free.app`
   - This is the URL you can share with others or access from mobile devices

2. **Test the app**:
   - Enter printer IP
   - Connect to printer
   - Try printing

## Summary of URLs

- **Backend ngrok URL**: `https://abc123.ngrok-free.app` (for API calls)
- **Frontend ngrok URL**: `https://xyz789.ngrok-free.app` (for accessing the app)
- **Backend local**: `http://localhost:5056` (internal)
- **Frontend local**: `http://localhost:3003` (internal)

## Important Notes

1. **Keep all terminals open** - if you close any terminal, that service stops
2. **ngrok URLs change** - Free ngrok URLs change every time you restart ngrok (unless you have a paid plan)
3. **Update .env.local** - Every time you get a new backend ngrok URL, update `.env.local` and restart the frontend
4. **CORS is configured** - The backend already allows ngrok origins
5. **Single ngrok session** - Using `ngrok start --all` runs both tunnels from one session (required for free plan)

## Troubleshooting

- **CORS errors**: Make sure the backend ngrok URL in `.env.local` matches your actual backend ngrok URL
- **Connection refused**: Make sure both backend and frontend are running
- **404 errors**: Check that ngrok URLs are correct and services are running on the right ports

