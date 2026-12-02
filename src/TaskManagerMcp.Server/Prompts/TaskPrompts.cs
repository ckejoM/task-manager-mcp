using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace TaskManagerMcp.Server.Prompt;

[McpServerPromptType]
public static class TaskPrompts
{
    [McpServerPrompt(Name = "weekly_review")]
    [Description("Weekly review of open and recently completed tasks. Uses list_tasks; never invents tasks.")]
    public static ChatMessage WeeklyReview() => new(ChatRole.User, """
        Help me do a weekly review of my tasks.
        1. Call list_tasks with status Open to see what is still unfinished.
        2. Call list_tasks with status Completed to see what was finished recently.
        3. Do not invent tasks or ids. Use only what the tools return.
        4. Summarize: what got done, what is overdue or due soon, and the top 3 things to focus on next.
        5. Do not change any task unless I ask you to.
        """);
}
