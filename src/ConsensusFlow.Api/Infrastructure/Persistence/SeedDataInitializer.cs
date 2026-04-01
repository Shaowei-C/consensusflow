using ConsensusFlow.Api.Modules.Audit;
using ConsensusFlow.Api.Modules.Cases;
using ConsensusFlow.Api.Modules.Templates;
using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Infrastructure.Persistence;

public sealed class SeedDataInitializer(ConsensusFlowDbContext db, ILogger<SeedDataInitializer> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.FormTemplates.AnyAsync(cancellationToken))
        {
            logger.LogInformation("種子資料已存在，跳過。");
            return;
        }

        logger.LogInformation("開始寫入種子資料...");

        // --- 範本 1: COF 申請 ---
        var cofTemplate = new FormTemplate
        {
            Id = Guid.NewGuid(),
            Code = "COF",
            Name = "COF 變更申請",
            Description = "跨部門零件變更討論流程（Change of Form）",
            DefaultOutputTarget = "ERP - 採購申請模組",
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        var cofVersion = new TemplateVersion
        {
            Id = Guid.NewGuid(),
            FormTemplateId = cofTemplate.Id,
            VersionNumber = 1,
            Status = TemplateVersionStatus.Published,
            Notes = "初始版本",
            OutputDefinitionJson = """{"sections":["summary","decisions","risks","owners"]}""",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        cofVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Key = "part-number", Label = "零件料號", FieldType = TemplateFieldType.Text, IsRequired = true, SortOrder = 1 });
        cofVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Key = "requesting-department", Label = "申請部門", FieldType = TemplateFieldType.Text, IsRequired = true, SortOrder = 2 });
        cofVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Key = "background", Label = "變更背景說明", FieldType = TemplateFieldType.Multiline, IsRequired = true, SortOrder = 3 });
        cofVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Key = "due-date", Label = "期望完成日", FieldType = TemplateFieldType.Date, IsRequired = true, SortOrder = 4 });
        cofVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Key = "project-code", Label = "專案代碼", FieldType = TemplateFieldType.Text, IsRequired = false, SortOrder = 5 });
        cofVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Key = "priority", Label = "優先等級", FieldType = TemplateFieldType.Select, IsRequired = true, SortOrder = 6, OptionsJson = """["Normal","High","Urgent"]""" });

        cofVersion.Topics.Add(new TemplateTopic { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Code = "technical-feasibility", Name = "技術可行性", Description = "評估替換零件的技術相容性與風險", OwnerDepartmentHint = "研發部", IsRequired = true, SortOrder = 1 });
        cofVersion.Topics.Add(new TemplateTopic { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Code = "schedule-impact", Name = "時程影響", Description = "評估對交貨時程的影響", OwnerDepartmentHint = "生管部", IsRequired = true, SortOrder = 2 });
        cofVersion.Topics.Add(new TemplateTopic { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Code = "quality-concern", Name = "品質疑慮", Description = "品質規格與驗證要求", OwnerDepartmentHint = "品保部", IsRequired = true, SortOrder = 3 });
        cofVersion.Topics.Add(new TemplateTopic { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Code = "cost-impact", Name = "成本影響", Description = "供應商報價與成本比較", OwnerDepartmentHint = "採購部", IsRequired = true, SortOrder = 4 });
        cofVersion.Topics.Add(new TemplateTopic { Id = Guid.NewGuid(), TemplateVersionId = cofVersion.Id, Code = "owner-assignment", Name = "負責人指定", Description = "確認各項目負責人與窗口", OwnerDepartmentHint = "專案管理", IsRequired = true, SortOrder = 5 });

        cofTemplate.Versions.Add(cofVersion);
        db.FormTemplates.Add(cofTemplate);

        // --- 範本 2: ECN 工程變更通知 ---
        var ecnTemplate = new FormTemplate
        {
            Id = Guid.NewGuid(),
            Code = "ECN",
            Name = "ECN 工程變更通知",
            Description = "工程變更跨部門確認流程",
            DefaultOutputTarget = "PLM - 變更管理模組",
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        var ecnVersion = new TemplateVersion
        {
            Id = Guid.NewGuid(),
            FormTemplateId = ecnTemplate.Id,
            VersionNumber = 1,
            Status = TemplateVersionStatus.Published,
            Notes = "初始版本",
            OutputDefinitionJson = """{"sections":["change_summary","impact_analysis","approvals"]}""",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        ecnVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = ecnVersion.Id, Key = "part-number", Label = "受影響料號", FieldType = TemplateFieldType.Text, IsRequired = true, SortOrder = 1 });
        ecnVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = ecnVersion.Id, Key = "requesting-department", Label = "提出部門", FieldType = TemplateFieldType.Text, IsRequired = true, SortOrder = 2 });
        ecnVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = ecnVersion.Id, Key = "background", Label = "變更原因", FieldType = TemplateFieldType.Multiline, IsRequired = true, SortOrder = 3 });
        ecnVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = ecnVersion.Id, Key = "due-date", Label = "生效日", FieldType = TemplateFieldType.Date, IsRequired = true, SortOrder = 4 });
        ecnVersion.Fields.Add(new TemplateField { Id = Guid.NewGuid(), TemplateVersionId = ecnVersion.Id, Key = "priority", Label = "緊急程度", FieldType = TemplateFieldType.Select, IsRequired = true, SortOrder = 5, OptionsJson = """["Normal","High","Urgent"]""" });

        ecnVersion.Topics.Add(new TemplateTopic { Id = Guid.NewGuid(), TemplateVersionId = ecnVersion.Id, Code = "design-review", Name = "設計審查", Description = "設計變更的技術審查", OwnerDepartmentHint = "研發部", IsRequired = true, SortOrder = 1 });
        ecnVersion.Topics.Add(new TemplateTopic { Id = Guid.NewGuid(), TemplateVersionId = ecnVersion.Id, Code = "manufacturing-impact", Name = "製造影響", Description = "對生產線與製程的影響評估", OwnerDepartmentHint = "製造部", IsRequired = true, SortOrder = 2 });
        ecnVersion.Topics.Add(new TemplateTopic { Id = Guid.NewGuid(), TemplateVersionId = ecnVersion.Id, Code = "quality-validation", Name = "品質驗證", Description = "變更後的品質驗證計畫", OwnerDepartmentHint = "品保部", IsRequired = true, SortOrder = 3 });

        ecnTemplate.Versions.Add(ecnVersion);
        db.FormTemplates.Add(ecnTemplate);

        // --- 範例案件: COF-2026-0001 ---
        var sampleCase = new ConsensusCase
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = cofVersion.Id,
            TemplateCode = "COF",
            TemplateVersionLabel = "v1",
            CaseNumber = "CF-2026-0001",
            Title = "COF 變更申請 — PN CAP-2200-X1",
            PartNumber = "CAP-2200-X1",
            RequestingDepartment = "採購部",
            Background = "原供應商（Vendor A）因產能問題無法繼續供貨 PCB 板上的電容 CAP-2200，需評估替代供應商（Vendor B）提供的相容零件 CAP-2200-X1。",
            DueDate = new DateOnly(2026, 4, 15),
            InitiatorName = "王小明",
            ProjectCode = "PRJ-2026-Q2",
            Priority = CasePriority.High,
            Status = CaseStatus.Draft,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        // 欄位值
        foreach (var field in cofVersion.Fields)
        {
            var value = field.Key switch
            {
                "part-number" => "CAP-2200-X1",
                "requesting-department" => "採購部",
                "background" => sampleCase.Background,
                "due-date" => "2026-04-15",
                "project-code" => "PRJ-2026-Q2",
                "priority" => "High",
                _ => string.Empty
            };

            sampleCase.FieldValues.Add(new CaseFieldValue
            {
                Id = Guid.NewGuid(),
                CaseId = sampleCase.Id,
                FieldKey = field.Key,
                FieldLabel = field.Label,
                Value = value,
                SortOrder = field.SortOrder
            });
        }

        // 參與者
        sampleCase.Participants.Add(new CaseParticipant { Id = Guid.NewGuid(), CaseId = sampleCase.Id, Name = "王小明", Department = "採購部", RoleTitle = "採購專員", Responsibility = "發起與追蹤案件進度", ParticipantRole = ParticipantRole.Initiator, JoinStatus = ParticipantJoinStatus.Joined });
        sampleCase.Participants.Add(new CaseParticipant { Id = Guid.NewGuid(), CaseId = sampleCase.Id, Name = "陳工程師", Department = "研發部", RoleTitle = "硬體工程師", Responsibility = "評估技術可行性", ParticipantRole = ParticipantRole.TopicOwner, JoinStatus = ParticipantJoinStatus.Joined });
        sampleCase.Participants.Add(new CaseParticipant { Id = Guid.NewGuid(), CaseId = sampleCase.Id, Name = "林品保", Department = "品保部", RoleTitle = "品保工程師", Responsibility = "品質規格確認", ParticipantRole = ParticipantRole.TopicOwner, JoinStatus = ParticipantJoinStatus.Joined });
        sampleCase.Participants.Add(new CaseParticipant { Id = Guid.NewGuid(), CaseId = sampleCase.Id, Name = "張經理", Department = "生管部", RoleTitle = "生管經理", Responsibility = "時程影響評估", ParticipantRole = ParticipantRole.Stakeholder, JoinStatus = ParticipantJoinStatus.Invited });

        // 議題（從範本）
        foreach (var topic in cofVersion.Topics)
        {
            sampleCase.Topics.Add(new CaseTopic
            {
                Id = Guid.NewGuid(),
                CaseId = sampleCase.Id,
                TemplateTopicId = topic.Id,
                Code = topic.Code,
                Name = topic.Name,
                Description = topic.Description,
                OwnerDepartmentHint = topic.OwnerDepartmentHint,
                IsRequired = topic.IsRequired,
                SortOrder = topic.SortOrder,
                Status = CaseTopicStatus.NotStarted
            });
        }

        db.Cases.Add(sampleCase);

        // 審計記錄
        db.AddCaseAudit(null, "seed.executed", AuditActorType.System, "system", "種子資料初始化完成：2 個範本、1 個案件");

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("種子資料寫入完成：2 個範本、1 個案件。");
    }
}
