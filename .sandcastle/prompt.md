# Context

<!-- Use !`command` to pull in dynamic context. Commands run inside the sandbox. -->
<!-- Example: !`git log --oneline -10` or !`gh issue list --state open --label Sandcastle --limit 100 --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'` -->

# Task

<!-- Describe what the agent should do. -->

# Verify

Before every commit, run these from the repo root and fix any failure:

1. `dotnet format --verify-no-changes` (run `dotnet format` to fix what it reports)
2. `dotnet build` (warnings are errors)
3. `dotnet test` (unit, bUnit and integration tests)

The integration tests use a SQL Server that is already running in this sandbox, through `MTG_TEST_CONNECTION`. Its log is `/tmp/sqlservr.log`. Don't skip or weaken a test to get a pass. If a check still fails, don't commit: say which one and why.

# Done

<!-- When the task is complete, output <promise>COMPLETE</promise> to signal early termination. -->
