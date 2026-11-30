import { defineConfig, devices } from '@playwright/test';

/**
 * See https://playwright.dev/docs/test-configuration.
 */
export default defineConfig({
  testDir: './tests',
  /* Run tests in files in parallel */
  fullyParallel: true,
  /* Fail the build on CI if you accidentally left test.only in the source code. */
  forbidOnly: !!process.env.CI,
  /* Retry on CI only */
  retries: process.env.CI ? 2 : 0,
  /* Opt out of parallel tests on CI. */
  workers: process.env.CI ? 1 : undefined,
  /* Reporter to use. See https://playwright.dev/docs/test-reporters */
  reporter: 'html',
  /* Shared settings for all the projects below. See https://playwright.dev/docs/api/class-testoptions. */
  use: {
    /* Base URL to use in actions like `await page.goto('/')`. */
    baseURL: 'http://localhost:5022',
  },

  /* Configure projects for major browsers */
  projects: [
    {
      name: 'msedge',
      use: { 
        ...devices['Desktop Edge'],
        // Uncomment the line below to connect to an existing Edge browser instance
        // This requires Edge to be running and accepting CDP connections on the default port
        // connectOptions: {
        //   wsEndpoint: 'ws://localhost:9222',  // Default CDP port for Edge
        // },
      },
    },
  ],

  /* Run your local dev server before starting the tests */
  webServer: {
    command: 'dotnet run --project STOM.API',
    url: 'http://localhost:5022/health/live',
    reuseExistingServer: !process.env.CI,
    stdout: 'ignore',
    stderr: 'pipe',
  },
});

