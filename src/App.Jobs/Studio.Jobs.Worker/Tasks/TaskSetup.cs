namespace Studio.Jobs.Worker.Tasks;

internal static class TaskSetup
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>A new kind of task needs a row in <c>jobs.task_kinds</c> and an <see cref="ITaskHandler"/> here.</summary>
        public void AddTasks()
        {
            builder.Services.AddSingleton<TaskStore>();
            builder.Services.AddSingleton<TaskRunner>();
        }
    }
}
