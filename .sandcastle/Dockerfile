FROM node:22-bookworm

# Install system dependencies
RUN apt-get update && apt-get install -y \
  git \
  curl \
  jq \
  && rm -rf /var/lib/apt/lists/*

# Install GitHub CLI
RUN curl -fsSL https://cli.github.com/packages/githubcli-archive-keyring.gpg \
  | dd of=/usr/share/keyrings/githubcli-archive-keyring.gpg \
  && echo "deb [arch=$(dpkg --print-architecture) signed-by=/usr/share/keyrings/githubcli-archive-keyring.gpg] https://cli.github.com/packages stable main" \
  | tee /etc/apt/sources.list.d/github-cli.list > /dev/null \
  && apt-get update && apt-get install -y gh \
  && rm -rf /var/lib/apt/lists/*

# Install the .NET SDK. Keep in step with global.json, which rolls forward but never back.
ARG DOTNET_SDK_VERSION=10.0.402
RUN curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh \
  && bash /tmp/dotnet-install.sh --version $DOTNET_SDK_VERSION --install-dir /usr/share/dotnet \
  && ln -s /usr/share/dotnet/dotnet /usr/local/bin/dotnet \
  && rm /tmp/dotnet-install.sh

# Install SQL Server 2025 for the integration tests. There is no Debian package; the
# Ubuntu 22.04 one matches bookworm's libraries.
RUN curl -fsSL https://packages.microsoft.com/keys/microsoft.asc \
  | gpg --dearmor -o /usr/share/keyrings/microsoft-prod.gpg \
  && echo "deb [arch=amd64 signed-by=/usr/share/keyrings/microsoft-prod.gpg] https://packages.microsoft.com/ubuntu/22.04/mssql-server-2025 jammy main" \
  | tee /etc/apt/sources.list.d/mssql-server.list > /dev/null \
  && apt-get update && apt-get install -y mssql-server \
  && rm -rf /var/lib/apt/lists/*

# ACCEPT_EULA accepts the SQL Server license terms; the Developer edition is for dev/test only.
# (sqlservr itself takes "Developer"; the documented "EnterpriseDeveloper" only works in mssql-conf.)
# main.mts starts the server and generates its sa password for each run.
ENV ACCEPT_EULA=Y \
  MSSQL_PID=Developer \
  MSSQL_MEMORY_LIMIT_MB=2048

# The repo is bind-mounted from Windows. ArtifactsPath keeps the Linux bin/obj out of it, so
# they don't clash with the host's, and autocrlf matches the CRLF checkout.
ENV ArtifactsPath=/home/agent/artifacts \
  DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  DOTNET_NOLOGO=1
RUN git config --system core.autocrlf true

# Build-args for UID/GID alignment: sandcastle docker build-image
# defaults these to the host user's UID/GID so image-built files
# and bind-mounted files share an owner without runtime chown.
ARG AGENT_UID=1000
ARG AGENT_GID=1000

# Rename the base image's "node" user to "agent" and align UID/GID.
RUN groupmod -o -g $AGENT_GID node && usermod -o -u $AGENT_UID -g $AGENT_GID -d /home/agent -m -l agent node

# SQL Server runs as the agent user, so that user must own its data directory.
RUN mkdir -p /var/opt/mssql && chown -R $AGENT_UID:$AGENT_GID /var/opt/mssql

USER ${AGENT_UID}:${AGENT_GID}

# Install Claude Code CLI
RUN curl -fsSL https://claude.ai/install.sh | bash

# Add Claude to PATH
ENV PATH="/home/agent/.local/bin:$PATH"

WORKDIR /home/agent

# In worktree sandbox mode, Sandcastle bind-mounts the git worktree at /home/agent/workspace
# and overrides the working directory to /home/agent/workspace at container start.
# Structure your Dockerfile so that /home/agent/workspace can serve as the project root.
ENTRYPOINT ["sleep", "infinity"]
