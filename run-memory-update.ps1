Set-Location 'C:\Dev\ConsensusFlow'
$task = @'
Read docs/project-memory.md and update it to reflect the current state of the project.

What has been completed since the last update:
1. ConsensusFlow.Portal - ASP.NET Core MVC project added at src/ConsensusFlow.Portal/
   - net10.0, IHttpClientFactory calling http://localhost:5123
   - 4 Controllers: HomeController, CasesController, TemplatesController, IntegrationsController
   - 10 Views matching prototype pages
   - Runs on port 5124
   - Build: 0 errors
2. frontend/ folder (React+Vite SPA) was created but ABANDONED - decision changed to use ASP.NET MVC instead
3. .gitignore updated to exclude .codex/, frontend/, temp scripts
4. tests/ folder added with placeholder test projects
5. All changes committed on branch vex/omx-bootstrap

Update docs/project-memory.md to reflect:
- Portal project existence and architecture
- Decision: no SPA frontend, use ASP.NET MVC Portal instead
- Current branch: vex/omx-bootstrap
- Latest commits shown by git log

After updating, commit with message: "docs: 更新 project-memory.md，記錄 Portal 實作與架構決策"
'@
claude --permission-mode bypassPermissions --print -p $task 2>&1
