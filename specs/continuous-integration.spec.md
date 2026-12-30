# Continuous integration

Run only the tests relevant to the change locally. Include affected callers and any browser scenarios that exercise the changed journey.

GitHub Actions runs the complete backend unit and SQL Server integration suites, the frontend unit suite, and the browser suites on pull requests targeting main, pushes to main, and merge queue checks. Feature branch pushes do not independently start the suite. New commits cancel superseded workflows for the same pull request.

Browser tests use isolated Aspire stacks for gameplay and password recovery. Gameplay installs Chromium and WebKit. Password recovery installs Chromium. The backend and frontend enforce 95% aggregate line coverage.

The Full test suite check passes only if every suite succeeds. Require that check and a pull request for merges into main in GitHub repository settings.

Verify that pushing an update to an open pull request targeting main creates one full workflow run on the pull request and cancels any superseded run for that pull request. Confirm that the required check retains its name and depends on every suite, and that password recovery runs using Chromium.

## CodeQL analysis

Run GitHub CodeQL advanced setup for C# and JavaScript/TypeScript on pull requests targeting main, pushes to main, and merge groups. Also support manual runs and a weekly scan of the default branch. Analyze both language groups without building or deploying. Publish the results to GitHub Code scanning and keep the Full test suite check independent. Verify that both language jobs produce analyses for the current PR commit and that the existing Full test suite job remains intact.
