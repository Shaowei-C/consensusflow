using ConsensusFlow.Api.Modules.AI;
using ConsensusFlow.Api.Modules.Audit;
using ConsensusFlow.Api.Modules.Cases;
using ConsensusFlow.Api.Modules.Closure;
using ConsensusFlow.Api.Modules.DataSources;
using ConsensusFlow.Api.Modules.Templates;
using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Infrastructure.Persistence;

public sealed class ConsensusFlowDbContext(DbContextOptions<ConsensusFlowDbContext> options)
    : DbContext(options)
{
    // Templates
    public DbSet<FormTemplate> FormTemplates => Set<FormTemplate>();
    public DbSet<TemplateVersion> TemplateVersions => Set<TemplateVersion>();
    public DbSet<TemplateField> TemplateFields => Set<TemplateField>();
    public DbSet<TemplateTopic> TemplateTopics => Set<TemplateTopic>();
    public DbSet<WorkflowTemplate> WorkflowTemplates => Set<WorkflowTemplate>();

    // DataSources
    public DbSet<DataSourceRegistry> DataSourceRegistries => Set<DataSourceRegistry>();

    // Cases
    public DbSet<ConsensusCase> Cases => Set<ConsensusCase>();
    public DbSet<CaseFieldValue> CaseFieldValues => Set<CaseFieldValue>();
    public DbSet<CaseParticipant> CaseParticipants => Set<CaseParticipant>();
    public DbSet<CaseTopic> CaseTopics => Set<CaseTopic>();
    public DbSet<CaseTopicOwner> CaseTopicOwners => Set<CaseTopicOwner>();
    public DbSet<DiscussionGroup> DiscussionGroups => Set<DiscussionGroup>();
    public DbSet<GroupMessage> GroupMessages => Set<GroupMessage>();

    // AI
    public DbSet<AiEvaluation> AiEvaluations => Set<AiEvaluation>();
    public DbSet<AiTopicResult> AiTopicResults => Set<AiTopicResult>();

    // Closure
    public DbSet<FinalOutputDraft> FinalOutputDrafts => Set<FinalOutputDraft>();
    public DbSet<WriteBackRecord> WriteBackRecords => Set<WriteBackRecord>();

    // Audit
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // DataSources
        modelBuilder.Entity<DataSourceRegistry>(b =>
        {
            b.ToTable("datasource_registry");
            b.HasKey(x => x.Id);
            b.Property(x => x.SourceConfigJson).HasColumnType("text");
            b.Property(x => x.OutputSchemaJson).HasColumnType("text");
            b.Property(x => x.ParamsJson).HasColumnType("text");
        });

        // Templates
        modelBuilder.Entity<FormTemplate>(b =>
        {
            b.ToTable("form_templates");
            b.HasKey(x => x.Id);
            b.Property(x => x.Code).HasMaxLength(64);
            b.Property(x => x.Name).HasMaxLength(256);
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.DefaultOutputTarget).HasMaxLength(256);
            b.HasIndex(x => x.Code).IsUnique();
            b.HasMany(x => x.Versions)
                .WithOne(x => x.FormTemplate)
                .HasForeignKey(x => x.FormTemplateId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TemplateVersion>(b =>
        {
            b.ToTable("template_versions");
            b.HasKey(x => x.Id);
            b.Property(x => x.Notes).HasMaxLength(2000);
            b.Property(x => x.OutputDefinitionJson).HasColumnType("text");
            b.HasMany(x => x.Fields)
                .WithOne(x => x.TemplateVersion)
                .HasForeignKey(x => x.TemplateVersionId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Topics)
                .WithOne(x => x.TemplateVersion)
                .HasForeignKey(x => x.TemplateVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TemplateField>(b =>
        {
            b.ToTable("template_fields");
            b.HasKey(x => x.Id);
            b.Property(x => x.Key).HasMaxLength(64);
            b.Property(x => x.Label).HasMaxLength(128);
            b.Property(x => x.OptionsJson).HasColumnType("text");
        });

        modelBuilder.Entity<TemplateTopic>(b =>
        {
            b.ToTable("template_topics");
            b.HasKey(x => x.Id);
            b.Property(x => x.Code).HasMaxLength(64);
            b.Property(x => x.Name).HasMaxLength(128);
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.OwnerDepartmentHint).HasMaxLength(128);
            b.Property(x => x.WorkflowJson).HasColumnType("text");
            b.Property(x => x.AiInstructions).HasColumnType("text");
            b.Property(x => x.TriggersJson).HasColumnType("text");
        });

        modelBuilder.Entity<WorkflowTemplate>(b =>
        {
            b.ToTable("workflow_templates");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(128);
            b.Property(x => x.WorkflowJson).HasColumnType("text");
        });

        // Cases
        modelBuilder.Entity<ConsensusCase>(b =>
        {
            b.ToTable("cases");
            b.HasKey(x => x.Id);
            b.Property(x => x.CaseNumber).HasMaxLength(32);
            b.Property(x => x.Title).HasMaxLength(256);
            b.Property(x => x.TemplateCode).HasMaxLength(64);
            b.Property(x => x.TemplateVersionLabel).HasMaxLength(32);
            b.Property(x => x.InitiatorName).HasMaxLength(128);
            b.Property(x => x.ProjectCode).HasMaxLength(128);
            b.HasIndex(x => x.CaseNumber).IsUnique();
            b.HasMany(x => x.FieldValues)
                .WithOne(x => x.ConsensusCase)
                .HasForeignKey(x => x.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Participants)
                .WithOne(x => x.ConsensusCase)
                .HasForeignKey(x => x.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Topics)
                .WithOne(x => x.ConsensusCase)
                .HasForeignKey(x => x.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Messages)
                .WithOne(x => x.ConsensusCase)
                .HasForeignKey(x => x.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.AiEvaluations)
                .WithOne(x => x.ConsensusCase)
                .HasForeignKey(x => x.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.FinalOutputDrafts)
                .WithOne(x => x.ConsensusCase)
                .HasForeignKey(x => x.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.WriteBackRecords)
                .WithOne(x => x.ConsensusCase)
                .HasForeignKey(x => x.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.DiscussionGroup)
                .WithOne(x => x.ConsensusCase)
                .HasForeignKey<DiscussionGroup>(x => x.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CaseFieldValue>(b =>
        {
            b.ToTable("case_field_values");
            b.HasKey(x => x.Id);
            b.Property(x => x.FieldKey).HasMaxLength(64);
            b.Property(x => x.FieldLabel).HasMaxLength(128);
            b.Property(x => x.Value).HasMaxLength(4000);
        });

        modelBuilder.Entity<CaseParticipant>(b =>
        {
            b.ToTable("case_participants");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(128);
            b.Property(x => x.Department).HasMaxLength(128);
            b.Property(x => x.RoleTitle).HasMaxLength(128);
            b.Property(x => x.Responsibility).HasMaxLength(256);
        });

        modelBuilder.Entity<CaseTopic>(b =>
        {
            b.ToTable("case_topics");
            b.HasKey(x => x.Id);
            b.Property(x => x.Code).HasMaxLength(64);
            b.Property(x => x.Name).HasMaxLength(128);
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.OwnerDepartmentHint).HasMaxLength(128);
            b.Property(x => x.LastSummary).HasMaxLength(4000);
            b.Property(x => x.ConfirmedBy).HasMaxLength(128);
            b.Property(x => x.WorkflowStateJson).HasColumnType("text");
            b.Property(x => x.CurrentStageId).HasMaxLength(64);
            b.Property(x => x.CurrentStageName).HasMaxLength(256);
            b.HasMany(x => x.Owners)
                .WithOne(x => x.Topic)
                .HasForeignKey(x => x.TopicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CaseTopicOwner>(b =>
        {
            b.ToTable("case_topic_owners");
            b.HasKey(x => x.Id);
            b.Property(x => x.EmployeeId).HasMaxLength(32);
            b.Property(x => x.Name).HasMaxLength(128);
            b.Property(x => x.Department).HasMaxLength(128);
        });

        modelBuilder.Entity<DiscussionGroup>(b =>
        {
            b.ToTable("discussion_groups");
            b.HasKey(x => x.Id);
            b.Property(x => x.Provider).HasMaxLength(64);
            b.Property(x => x.Name).HasMaxLength(128);
            b.Property(x => x.ExternalGroupId).HasMaxLength(256);
        });

        modelBuilder.Entity<GroupMessage>(b =>
        {
            b.ToTable("group_messages");
            b.HasKey(x => x.Id);
            b.Property(x => x.ExternalMessageId).HasMaxLength(128);
            b.Property(x => x.SenderName).HasMaxLength(128);
            b.Property(x => x.SenderDepartment).HasMaxLength(128);
            b.Property(x => x.Content).HasMaxLength(4000);
            b.Property(x => x.TopicCode).HasMaxLength(64);
            b.HasIndex(x => new { x.CaseId, x.ExternalMessageId }).IsUnique();
        });

        // AI
        modelBuilder.Entity<AiEvaluation>(b =>
        {
            b.ToTable("ai_evaluations");
            b.HasKey(x => x.Id);
            b.Property(x => x.Summary).HasMaxLength(4000);
            b.Property(x => x.RequestedBy).HasMaxLength(128);
            b.HasMany(x => x.TopicResults)
                .WithOne(x => x.AiEvaluation)
                .HasForeignKey(x => x.AiEvaluationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AiTopicResult>(b =>
        {
            b.ToTable("ai_topic_results");
            b.HasKey(x => x.Id);
            b.Property(x => x.TopicCode).HasMaxLength(64);
            b.Property(x => x.TopicName).HasMaxLength(128);
            b.Property(x => x.Verdict).HasMaxLength(64);
            b.Property(x => x.Reasoning).HasMaxLength(4000);
        });

        // Closure
        modelBuilder.Entity<FinalOutputDraft>(b =>
        {
            b.ToTable("final_output_drafts");
            b.HasKey(x => x.Id);
            b.Property(x => x.Summary).HasMaxLength(4000);
            b.Property(x => x.TopicConclusionsJson).HasColumnType("text");
            b.Property(x => x.StructuredPayloadJson).HasColumnType("text");
            b.Property(x => x.Risks).HasMaxLength(4000);
            b.Property(x => x.TargetSystem).HasMaxLength(128);
            b.Property(x => x.DocumentNumber).HasMaxLength(128);
            b.Property(x => x.ReviewedBy).HasMaxLength(128);
        });

        modelBuilder.Entity<WriteBackRecord>(b =>
        {
            b.ToTable("write_back_records");
            b.HasKey(x => x.Id);
            b.Property(x => x.TargetSystem).HasMaxLength(128);
            b.Property(x => x.DocumentNumber).HasMaxLength(128);
            b.Property(x => x.RequestPayloadJson).HasColumnType("text");
            b.Property(x => x.ResponsePayloadJson).HasColumnType("text");
            b.Property(x => x.CorrelationId).HasMaxLength(128);
        });

        // Audit
        modelBuilder.Entity<AuditEntry>(b =>
        {
            b.ToTable("audit_entries");
            b.HasKey(x => x.Id);
            b.Property(x => x.EventType).HasMaxLength(128);
            b.Property(x => x.ActorName).HasMaxLength(128);
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.PayloadJson).HasColumnType("text");
            b.HasIndex(x => x.CaseId);
            b.HasIndex(x => x.OccurredAtUtc);
        });
    }
}
