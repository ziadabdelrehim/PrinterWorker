# ngrok Deployment Helper Script
# This script helps you start both backend and frontend with ngrok

Write-Host "=== ngrok Deployment Helper ===" -ForegroundColor Cyan
Write-Host ""

# Check if ngrok is installed
try {
    $ngrokVersion = ngrok version 2>&1
    Write-Host "✓ ngrok is installed" -ForegroundColor Green
} catch {
    Write-Host "✗ ngrok is not installed or not in PATH" -ForegroundColor Red
    Write-Host "Download from: https://ngrok.com/download" -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "Step 1: Start Backend (.NET Helper)" -ForegroundColor Yellow
Write-Host "  Terminal 1: cd 'D:\Whizz Marketing Project\Printer\printer-helper-dotnet'"
Write-Host "  Terminal 1: dotnet run --launch-profile http"
Write-Host ""

Write-Host "Step 2: Start ngrok for Backend (port 5056)" -ForegroundColor Yellow
Write-Host "  Terminal 2: ngrok http 5056"
Write-Host "  Copy the HTTPS URL (e.g., https://abc123.ngrok-free.app)"
Write-Host ""

Write-Host "Step 3: Update .env.local with Backend ngrok URL" -ForegroundColor Yellow
Write-Host "  Edit: printer-app/.env.local"
Write-Host "  Set: NEXT_PUBLIC_API_URL=https://YOUR_BACKEND_NGROK_URL"
Write-Host ""

Write-Host "Step 4: Start Frontend (Next.js)" -ForegroundColor Yellow
Write-Host "  Terminal 3: cd 'D:\Whizz Marketing Project\Printer\printer-app'"
Write-Host "  Terminal 3: npm run dev -- -p 3003"
Write-Host ""

Write-Host "Step 5: Start ngrok for Frontend (port 3003)" -ForegroundColor Yellow
Write-Host "  Terminal 4: ngrok http 3003"
Write-Host "  Copy the HTTPS URL (e.g., https://xyz789.ngrok-free.app)"
Write-Host ""

Write-Host "Step 6: Access Your App" -ForegroundColor Yellow
Write-Host "  Open browser: https://YOUR_FRONTEND_NGROK_URL"
Write-Host ""

Write-Host "=== Important Notes ===" -ForegroundColor Cyan
Write-Host "- Keep all 4 terminals open"
Write-Host "- ngrok URLs change each time you restart (free plan)"
Write-Host "- Update .env.local and restart frontend if backend URL changes"
Write-Host ""

Write-Host "Press any key to open the deployment guide..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

