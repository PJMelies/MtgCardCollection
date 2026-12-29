import { randomBytes } from "node:crypto";
import { run, claudeCode } from "@ai-hero/sandcastle";
import { docker } from "@ai-hero/sandcastle/sandboxes/docker";

// Blank template: customize this to build your own orchestration.
// Run this with: npx tsx .sandcastle/main.mts
// Or add to package.json scripts: "sandcastle": "npx tsx .sandcastle/main.mts"

// Password of the throwaway SQL Server inside the sandbox, new for each run.
const saPassword = `Aa1-${randomBytes(24).toString("hex")}`;

// Starts SQL Server in the background and waits until it accepts connections.
const startSqlServer = `
setsid nohup /opt/mssql/bin/sqlservr > /tmp/sqlservr.log 2>&1 < /dev/null &
pid=$!
for i in $(seq 90); do
  grep -aq "Recovery is complete" /tmp/sqlservr.log && exit 0
  kill -0 $pid 2> /dev/null || break
  sleep 1
done
tail -n 50 /tmp/sqlservr.log >&2
exit 1
`;

await run({
  agent: claudeCode("opus"),
  sandbox: docker({
    env: {
      MSSQL_SA_PASSWORD: saPassword,
      MTG_TEST_CONNECTION: `Server=localhost;Database=MtgCardCollection_Tests;User Id=sa;Password=${saPassword};TrustServerCertificate=True`,
    },
  }),
  promptFile: "./.sandcastle/prompt.md",
  // No copyToWorktree: the repo itself is bind-mounted, and the host's bin/obj are Windows builds.
  hooks: {
    sandbox: {
      // These run in parallel.
      onSandboxReady: [
        { command: "dotnet tool restore && dotnet restore", timeoutMs: 600_000 },
        { command: startSqlServer, timeoutMs: 120_000 },
      ],
    },
  },
});
