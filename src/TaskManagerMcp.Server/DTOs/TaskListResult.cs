using System;
using System.Collections.Generic;
using System.Text;
using TaskManagerMcp.Server.Data;

namespace TaskManagerMcp.Server.DTOs;

public enum TaskStatusFilter { Open, Completed, All }

public record TaskListResult(IReadOnlyList<TaskItem> Items, int Total, int Offset, int Limit);
