# Playwright Test Configuration

This project uses Playwright for API and E2E testing. The test suite is configured to run against the STOM API (`http://localhost:5022`).

## Browser Configuration

### Default: Edge Browser (Standalone)

By default, Playwright will launch a new **Microsoft Edge** browser instance for each test run:

```bash
npm test
```

This approach:
- ✅ Launches a fresh Edge browser
- ✅ Isolates each test run
- ✅ Works well for CI/CD environments
- ✅ Cleans up automatically after tests complete

---

## Advanced: Connect to Existing Edge Browser

You can configure Playwright to connect to an **already-open Edge browser**, which allows you to:
- Reuse an existing browser window
- Keep the browser open between test runs
- Inspect the page state manually during/after tests
- Avoid repeated browser launches for faster iterations

### Setup Instructions

#### Step 1: Close Any Existing Edge Processes

```powershell
# PowerShell - close all Edge processes
Get-Process msedge -ErrorAction SilentlyContinue | Stop-Process -Force
```

#### Step 2: Launch Edge with Remote Debugging

Open a new command/PowerShell window and run:

```powershell
# PowerShell
& "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" --remote-debugging-port=9222 http://localhost:5049
```

Or if Edge is in a different location, use:

```powershell
# Find Edge automatically
$edgePath = (Get-Command msedge -ErrorAction SilentlyContinue).Source
if ($edgePath) {
    & $edgePath --remote-debugging-port=9222 http://localhost:5049
} else {
    Write-Host "Edge not found in PATH. Please launch manually or add Edge to PATH."
}
```

**What this does:**
- Launches Microsoft Edge
- Enables remote debugging on port `9222` (Chrome DevTools Protocol)
- Navigates to STOM app at `http://localhost:5049`

#### Step 3: Enable CDP Connection in Playwright Config

Edit `playwright.config.ts` and uncomment the `connectOptions` section:

```typescript
projects: [
  {
    name: 'msedge',
    use: { 
      ...devices['Desktop Edge'],
      connectOptions: {
        wsEndpoint: 'ws://localhost:9222',  // Connect to running Edge
      },
    },
  },
],
```

#### Step 4: Run Playwright Tests

```bash
npm test
```

**What happens:**
- Playwright connects to the already-running Edge browser on port `9222`
- Tests run against existing browser pages
- Browser stays open after tests complete
- You can inspect page state manually

---

## Running Specific Tests

### Run a Single Test File

```bash
# Run only Section 8 validation tests
npx playwright test tests/section-8-core-validation.spec.ts
```

### Run Tests Matching a Pattern

```bash
# Run all tests with "login" in the name
npx playwright test -g "login"
```

### Run Tests in Debug Mode

```bash
# Launch Playwright Inspector for step-by-step debugging
npx playwright test --debug
```

### View Test Report

After tests run, view the HTML report:

```bash
npx playwright show-report
```

---

## Configuration Details

### Base URL

All tests use `http://localhost:5022` as the base URL for API calls.

If you need to test against a different server, you can override it:

```bash
npm test -- --base-url=http://localhost:5022
```

### Web Server Auto-Start

The configuration includes a `webServer` section that:
- **Automatically starts** the STOM.API project
- Waits for `http://localhost:5022/health/live` to be ready
- Reuses the existing server if already running (unless `CI` env var is set)
- Runs `dotnet run --project STOM.API` before tests

To disable auto-start and use a manually-running server:

```bash
# Set PLAYWRIGHT_NO_WEBSERVER to skip auto-start
$env:PLAYWRIGHT_NO_WEBSERVER = "1"
npm test
```

---

## Troubleshooting

### "Cannot connect to ws://localhost:9222"

**Problem:** Playwright can't find the Edge browser with CDP enabled.

**Solution:**
1. Verify Edge is running: `Get-Process msedge`
2. Verify port 9222 is open: `Test-NetConnection localhost -Port 9222`
3. Comment out `connectOptions` to launch a fresh browser instead
4. Check Edge startup command uses `--remote-debugging-port=9222`

### "Port 5022 is already in use"

**Problem:** STOM.API is already running and can't start another instance.

**Solution:**
- Either kill the existing process: `Get-Process dotnet | Stop-Process -Force`
- Or disable auto-start: `$env:PLAYWRIGHT_NO_WEBSERVER = "1"`

### Tests timeout or hang

**Problem:** Tests are waiting for responses that never come.

**Solution:**
1. Check if STOM.API is running: `curl http://localhost:5022/health/live`
2. Check if the database is connected: `curl http://localhost:5022/health/ready`
3. Increase timeout in test: `.toHaveStatus(200, { timeout: 10000 })`

### "API returned 401 Unauthorized" on protected endpoints

**Problem:** Tests trying to access admin endpoints without authentication.

**Solution:**
- Login tests use public endpoint and pass validation
- Admin tests expect 401 (unauthenticated users)
- For authenticated tests, implement login flow in test setup

---

## Test Files

| File | Purpose |
|------|---------|
| `tests/section-8-core-validation.spec.ts` | Validation tests for Section 8 (input validation, error handling) |

## CI/CD Configuration

For CI/CD environments:
- Set environment variable `CI=true` to skip reusing existing servers
- Playwright will launch fresh browsers and servers for each run
- Tests run sequentially (1 worker) instead of parallel

```bash
# Example GitHub Actions
env:
  CI: true
run: npm test
```

---

## Common Test Patterns

### Testing Validation Errors

```typescript
test('should reject missing field', async ({ request }) => {
  const response = await request.post(`${API_URL}/endpoint`, {
    data: { /* missing required field */ },
  });

  expect(response.status()).toBe(400);
  const error = await response.json();
  expect(error.errors?.FieldName).toBeDefined();
});
```

### Testing Protected Endpoints

```typescript
test('should return 401 for unauthenticated access', async ({ request }) => {
  const response = await request.get(`${API_URL}/admin/protected-endpoint`);
  
  expect(response.status()).toBe(401);
});
```

### Checking Health Endpoints

```typescript
test('liveness check', async ({ request }) => {
  const response = await request.get('http://localhost:5022/health/live');
  
  expect(response.status()).toBe(200);
  const body = await response.json();
  expect(body.Status).toBe('Alive');
});
```

---

## Cleaning After Testing

Playwright generates test reports and temporary files after each test run. Keep your repository clean by removing these artifacts.

### Quick Cleanup

```bash
# Remove all Playwright test artifacts
npm run clean
```

If `npm run clean` is not configured, use PowerShell:

```powershell
# PowerShell - remove test artifacts
Remove-Item ".\playwright-report" -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item ".\.playwright" -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item ".\test-results" -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "✅ Cleaned: playwright-report, .playwright, test-results"
```

### What Gets Cleaned

| Directory | Purpose | Safe to Delete |
|-----------|---------|---|
| `playwright-report/` | HTML test report | ✅ Yes (re-generated on next run) |
| `.playwright/` | Downloaded browsers | ⚠️ Optional (re-downloaded if deleted, takes time) |
| `test-results/` | Test artifacts and videos | ✅ Yes (re-generated on next run) |

### Cleaning Strategy

**After Each Test Run:**
```powershell
# Keep only the latest report, remove old artifacts
Remove-Item ".\test-results" -Recurse -Force -ErrorAction SilentlyContinue
```

**Before Committing:**
```powershell
# Clean everything before committing to avoid cluttering git
Remove-Item ".\playwright-report" -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item ".\test-results" -Recurse -Force -ErrorAction SilentlyContinue
```

**Full System Clean:**
```powershell
# Nuclear option - clean everything including browsers (will re-download on next run)
Remove-Item ".\playwright-report" -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item ".\.playwright" -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item ".\test-results" -Recurse -Force -ErrorAction SilentlyContinue
# Re-install browsers for clean state
npx playwright install
```

### Configure Git to Ignore Test Artifacts

If not already configured, add this to `.gitignore`:

```
# Playwright test artifacts
playwright-report/
test-results/
.playwright/
```

### Automation: Add npm Script

Add a `clean` script to `package.json`:

```json
{
  "scripts": {
    "test": "playwright test",
    "clean": "Remove-Item './playwright-report' -Recurse -Force -ErrorAction SilentlyContinue; Remove-Item './test-results' -Recurse -Force -ErrorAction SilentlyContinue",
    "test:clean": "npm run test && npm run clean"
  }
}
```

Then use:
```bash
npm run clean              # Clean artifacts
npm run test:clean         # Run tests and auto-clean after
```

---

## Resources

- [Playwright Documentation](https://playwright.dev/)
- [Chrome DevTools Protocol](https://chromedevtools.github.io/devtools-protocol/)
- [Edge Remote Debugging](https://learn.microsoft.com/en-us/microsoft-edge/devtools-guide-chromium/remote-debugging/windows)
- [Test Configuration API](https://playwright.dev/docs/api/class-testconfig)

---

## Quick Reference

| Command | Purpose |
|---------|---------|
| `npm test` | Run all tests with current config (new Edge instance by default) |
| `npm test -- -g "pattern"` | Run tests matching pattern |
| `npm test -- tests/file.spec.ts` | Run specific test file |
| `npx playwright test --debug` | Run tests in debug mode (Inspector) |
| `npx playwright show-report` | View HTML test report |
| `npm install` | Install/update Playwright dependencies |
| `npx playwright install` | Install Playwright browsers |
| `npx playwright install msedge` | Install Edge browser for Playwright |

---

## Configuration File

The Playwright configuration is defined in `playwright.config.ts`:

```typescript
{
  testDir: './tests',
  fullyParallel: true,
  use: { baseURL: 'http://localhost:5022' },
  projects: [{ name: 'msedge', use: { ...devices['Desktop Edge'] } }],
  webServer: {
    command: 'dotnet run --project STOM.API',
    url: 'http://localhost:5022/health/live',
    reuseExistingServer: !process.env.CI,
  },
}
```

To connect to existing Edge browser, uncomment `connectOptions: { wsEndpoint: 'ws://localhost:9222' }` in the config.
