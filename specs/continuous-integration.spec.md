# Continuous integration

Run only the tests relevant to the change locally. Include affected callers and any browser scenarios that exercise the changed journey.

GitHub Actions runs the complete backend unit and SQL Server integration suites, the frontend unit suite, and the browser suites on every push and on pull requests targeting main. Browser tests use isolated Aspire stacks for gameplay and password recovery. The backend and frontend enforce 95% aggregate line coverage.

The Full test suite check passes only if every suite succeeds. Require that check and a pull request for merges into main in GitHub repository settings.

Verify that a pushed branch runs every suite, that a pull request targeting main receives the check, and that GitHub blocks the merge while the check is pending or failing.
