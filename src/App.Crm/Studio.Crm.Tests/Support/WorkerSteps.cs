using Npgsql;

namespace Studio.Crm.Tests.Support;

/// <summary>What the worker says about offers. It is not in these tests, so they say it instead.</summary>
internal static class WorkerSteps
{
    extension(NpgsqlConnection app)
    {
        public Task DrawnAsync(Guid document) =>
            app.ExecuteAsync("call crm_internal.offer_document_drawn(@document, 10, sha256('x'))", new { document });

        /// <summary>The mail server took it.</summary>
        public Task AcceptedAsync(Guid mail) =>
            app.ExecuteAsync("call crm_internal.offer_mail_accepted(@mail)", new { mail });

        /// <summary>The end of the task, on behalf of whoever this connection belongs to.</summary>
        public Task SentAsync(Guid mail) => app.ExecuteAsync("call crm_internal.offer_mail_sent(@mail)", new { mail });
    }

    extension(NpgsqlConnection admin)
    {
        public Task<Guid> DocumentAsync(Guid offer) =>
            admin.OneAsync<Guid>("select id from crm.offer_documents where offer_id = @offer", new { offer });

        /// <summary>The last one.</summary>
        public Task<Guid> MailAsync(Guid offer) =>
            admin.OneAsync<Guid>(
                """
                select m.id from crm.offer_mails m join crm.offer_documents d on d.id = m.document_id
                where d.offer_id = @offer order by m.id desc limit 1
                """,
                new { offer }
            );

        /// <summary>One attempt at the only task about this thing.</summary>
        public async Task FailAsync(Guid subject, bool isFinal)
        {
            await admin.ExecuteAsync(
                "update jobs.tasks set due_at = now(), status = 'published' where subject_id = @subject",
                new { subject }
            );
            var run = await admin.OneAsync<Guid>(
                """
                select r.run_id from jobs.tasks t, jobs_internal.task_start(t.id, t.attempts) r
                where t.subject_id = @subject
                """,
                new { subject }
            );
            await admin.ExecuteAsync(
                "call jobs_internal.task_fail(@run, 'code', 'Why', @isFinal)",
                new { run, isFinal }
            );
        }
    }
}
