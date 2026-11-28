# 问题跟踪器：GitHub

本项目的问题与规格存放在 GitHub Issues 中。所有操作使用 `gh` CLI。

## 约定

- **创建问题**：`gh issue create --title "..." --body "..."`。多行正文使用 heredoc。
- **读取问题**：`gh issue view <number> --json number,title,body,labels,comments`。
- **列出问题**：`gh issue list --state open --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'`，并按需添加 `--label` 与 `--state` 过滤条件。
- **将问题设为父问题的子问题**：`gh issue create --parent <parent> ...`，或稍后执行 `gh issue edit <parent> --add-sub-issue <child>`（需要 `gh` 2.94+）。旧版 `gh` 使用 `gh api --method POST repos/<owner>/<repo>/issues/<parent>/sub_issues -F sub_issue_id=<child-db-id>`，其中使用数据库 ID，而非问题编号。若无法使用子问题，在子问题正文顶部添加 `Part of #<parent>`。
- **阻塞关系**：使用 GitHub **原生问题依赖**，这是规范且可在界面中查看的表示方式。通过 `gh issue create --blocked-by <n>,<n> ...` 或 `gh issue edit <child> --add-blocked-by <blocker>` 添加依赖（需要 `gh` 2.94+）。旧版 `gh` 使用 `gh api --method POST repos/<owner>/<repo>/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-db-id>`，其中 `<blocker-db-id>` 是阻塞问题的数字数据库 ID（通过 `gh api repos/<owner>/<repo>/issues/<n> --jq .id` 获取），不是 `#number` 或 `node_id`。若不支持依赖，则在子问题正文顶部使用 `Blocked by: #<n>, #<n>`。所有阻塞问题关闭后，该问题才算解除阻塞。
- **统计未关闭的阻塞问题**：`gh api repos/<owner>/<repo>/issues/<n> --jq .issue_dependencies_summary.blocked_by`。返回值只包含未关闭的阻塞问题；`0` 表示可以开始。`gh issue view <n> --json blockedBy` 也会列出已关闭的阻塞问题，因此需使用 `--jq '[.blockedBy.nodes[] | select(.state == "OPEN")] | length'` 过滤。
- **评论问题**：`gh issue comment <number> --body "..."`
- **添加或移除标签**：`gh issue edit <number> --add-label "..."` / `--remove-label "..."`
- **关闭问题**：先执行 `gh issue comment <number> --body "..."` 发布说明，再执行 `gh issue close <number>`。对于已经关闭的问题，`gh issue close --comment` 会忽略评论但仍以成功状态退出。

通过 `git remote -v` 推断目标仓库；在克隆目录中运行时，`gh` 会自动完成推断。

只能向用户自己的仓库提交问题。除非用户拥有 `mattpocock/skills`（这些技能的来源仓库），否则不要向该仓库提交问题。在 Fork 中，`gh` 可能默认指向上游父仓库，因此每次会话首次执行 `gh issue create` 之前，都要通过 `gh repo view --json nameWithOwner` 检查目标仓库；如果不是用户自己的仓库，应先向用户确认。

## 将 PR 作为待处理项

**PRs as a request surface: no.**（如果本项目将外部 PR 视为功能请求，请改为 `yes`；`/triage` 会读取此配置值。）

设置为 `yes` 后，PR 使用与问题相同的标签和状态，并通过对应的 `gh pr` 命令处理：

- **读取 PR**：执行 `gh pr view <number>`，再执行 `gh pr view <number> --comments`。在非 TTY 环境中，`--comments` 只输出评论，不输出正文。使用 `gh pr diff <number>` 查看差异。
- **列出待分诊的外部 PR**：`gh api --paginate 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | select(.author_association | IN("OWNER","MEMBER","COLLABORATOR") | not) | {number, title, author: .user.login, author_association, labels: [.labels[].name]}'`。
- **评论、添加标签、移除标签或关闭**：`gh pr comment`、`gh pr edit --add-label` / `--remove-label`、`gh pr close`。

GitHub 的问题与 PR 共用编号空间，因此裸编号 `#42` 可能是问题，也可能是 PR。先用 `gh pr view 42` 解析，失败后再用 `gh issue view 42`。

## 当技能要求“发布到问题跟踪器”时

创建一个 GitHub Issue。

## 当技能要求“获取相关工单”时

按照上文“读取问题”的步骤操作。

## Wayfinding 操作

供 `/wayfinder` 使用。**地图**是一个问题，**子问题**是工单。

- **地图**：创建一个标记为 `wayfinder:map` 的问题，正文包含 Notes、Decisions-so-far 和 Fog。使用 `gh issue create --label wayfinder:map`。
- **子工单**：按照上文“将问题设为父问题的子问题”创建与地图关联的 GitHub 子问题。若不支持子问题，则在问题正文中加入地图中的任务列表，并在子问题正文顶部添加 `Part of #<map>`。使用 `wayfinder:<type>` 标签，类型为 `research`、`prototype`、`grilling` 或 `task`。在问题被认领后，将其分配给负责的开发者。
- **阻塞关系**：参见“约定”中的“阻塞关系”。
- **前沿查询**：列出地图下未关闭的子问题（`gh issue list --state open`，限定到子问题或任务列表），排除存在未关闭阻塞项的问题（参见“统计未关闭的阻塞问题”，或检查 `Blocked by` 行中的未关闭问题），也排除已有负责人的问题；按照地图顺序选择第一个符合条件的工单。
- **认领**：执行 `gh issue edit <n> --add-assignee @me`。这是会话中的第一次写入操作。
- **解决**：发布 `gh issue comment <n> --body "<answer>"`，执行 `gh issue close <n>`，然后将上下文指针（摘要与链接）追加到地图的 Decisions-so-far 中。
