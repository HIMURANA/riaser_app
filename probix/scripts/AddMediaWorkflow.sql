BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    ALTER TABLE [product_follow_up] ADD [media_request_id] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN

                    UPDATE product_basic_info SET property_id = LTRIM(RTRIM(property_id))
                    WHERE property_id IS NOT NULL AND property_id <> LTRIM(RTRIM(property_id));
                    UPDATE product_basic_info SET property_id = NULL WHERE property_id = '';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    DECLARE @var0 sysname;
    SELECT @var0 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[product_basic_info]') AND [c].[name] = N'property_id');
    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [product_basic_info] DROP CONSTRAINT [' + @var0 + '];');
    ALTER TABLE [product_basic_info] ALTER COLUMN [property_id] nvarchar(50) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    ALTER TABLE [leads] ADD [ad_campaign_id] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    ALTER TABLE [leads] ADD [meta_ad_id] nvarchar(50) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    ALTER TABLE [leads] ADD [meta_leadgen_id] nvarchar(50) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE TABLE [media_request] (
        [Id] int NOT NULL IDENTITY,
        [product_id] int NOT NULL,
        [follow_up_id] int NULL,
        [requested_by] int NOT NULL,
        [priority] int NOT NULL,
        [shoot_type] int NOT NULL,
        [plan_note] nvarchar(2000) NULL,
        [preferred_date] bigint NOT NULL,
        [scheduled_date] bigint NULL,
        [assignee_id] int NULL,
        [shoot_done_at] bigint NULL,
        [raw_media_link] nvarchar(1000) NULL,
        [reshoot_count] int NOT NULL,
        [status] int NOT NULL,
        [status_changed_at] bigint NOT NULL,
        [remarks] nvarchar(1000) NULL,
        [created_by] int NOT NULL,
        [updated_by] int NULL,
        [created_at] bigint NOT NULL,
        [updated_at] bigint NULL,
        CONSTRAINT [PK_media_request] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_media_request_product_basic_info_product_id] FOREIGN KEY ([product_id]) REFERENCES [product_basic_info] ([Id]),
        CONSTRAINT [FK_media_request_product_follow_up_follow_up_id] FOREIGN KEY ([follow_up_id]) REFERENCES [product_follow_up] ([Id]),
        CONSTRAINT [FK_media_request_users_assignee_id] FOREIGN KEY ([assignee_id]) REFERENCES [users] ([Id]),
        CONSTRAINT [FK_media_request_users_requested_by] FOREIGN KEY ([requested_by]) REFERENCES [users] ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE TABLE [ad_campaign] (
        [Id] int NOT NULL IDENTITY,
        [request_id] int NOT NULL,
        [product_id] int NOT NULL,
        [name] nvarchar(300) NOT NULL,
        [platform] int NOT NULL,
        [objective] int NOT NULL,
        [budget_type] int NOT NULL,
        [budget_amount] decimal(12,2) NOT NULL,
        [planned_start_at] bigint NULL,
        [planned_end_at] bigint NULL,
        [audience_locations] nvarchar(max) NULL,
        [age_min] int NULL,
        [age_max] int NULL,
        [gender] int NOT NULL,
        [audience_interests] nvarchar(max) NULL,
        [audience_note] nvarchar(2000) NULL,
        [primary_text] nvarchar(2000) NULL,
        [headline] nvarchar(255) NULL,
        [description] nvarchar(500) NULL,
        [cta] nvarchar(50) NULL,
        [image_ids] nvarchar(max) NULL,
        [video_link] nvarchar(1000) NULL,
        [lead_form_id] nvarchar(50) NULL,
        [status] int NOT NULL,
        [publish_mode] int NULL,
        [meta_campaign_id] nvarchar(50) NULL,
        [meta_adset_id] nvarchar(50) NULL,
        [meta_creative_id] nvarchar(50) NULL,
        [meta_ad_id] nvarchar(50) NULL,
        [meta_effective_status] nvarchar(50) NULL,
        [last_error] nvarchar(2000) NULL,
        [published_at] bigint NULL,
        [published_by] int NULL,
        [last_synced_at] bigint NULL,
        [created_by] int NOT NULL,
        [updated_by] int NULL,
        [created_at] bigint NOT NULL,
        [updated_at] bigint NULL,
        CONSTRAINT [PK_ad_campaign] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ad_campaign_media_request_request_id] FOREIGN KEY ([request_id]) REFERENCES [media_request] ([Id]),
        CONSTRAINT [FK_ad_campaign_product_basic_info_product_id] FOREIGN KEY ([product_id]) REFERENCES [product_basic_info] ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE TABLE [media_edit_task] (
        [Id] int NOT NULL IDENTITY,
        [request_id] int NOT NULL,
        [kind] int NOT NULL,
        [assignee_id] int NULL,
        [est_start_at] bigint NULL,
        [est_complete_at] bigint NULL,
        [completed_at] bigint NULL,
        [output_link] nvarchar(1000) NULL,
        [status] int NOT NULL,
        [remarks] nvarchar(1000) NULL,
        [created_by] int NOT NULL,
        [updated_by] int NULL,
        [created_at] bigint NOT NULL,
        [updated_at] bigint NULL,
        CONSTRAINT [PK_media_edit_task] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_media_edit_task_media_request_request_id] FOREIGN KEY ([request_id]) REFERENCES [media_request] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_media_edit_task_users_assignee_id] FOREIGN KEY ([assignee_id]) REFERENCES [users] ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE TABLE [media_request_log] (
        [Id] int NOT NULL IDENTITY,
        [request_id] int NOT NULL,
        [from_status] int NULL,
        [to_status] int NOT NULL,
        [old_date] bigint NULL,
        [new_date] bigint NULL,
        [reason] nvarchar(1000) NULL,
        [note] nvarchar(1000) NULL,
        [created_by] int NOT NULL,
        [updated_by] int NULL,
        [created_at] bigint NOT NULL,
        [updated_at] bigint NULL,
        CONSTRAINT [PK_media_request_log] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_media_request_log_media_request_request_id] FOREIGN KEY ([request_id]) REFERENCES [media_request] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE TABLE [ad_performance_daily] (
        [Id] int NOT NULL IDENTITY,
        [campaign_id] int NOT NULL,
        [date] int NOT NULL,
        [impressions] bigint NOT NULL,
        [reach] bigint NOT NULL,
        [clicks] bigint NOT NULL,
        [ctr] decimal(9,4) NOT NULL,
        [spend] decimal(12,2) NOT NULL,
        [leads] int NOT NULL,
        [cost_per_lead] decimal(12,2) NULL,
        [raw_json] nvarchar(max) NULL,
        [created_by] int NOT NULL,
        [updated_by] int NULL,
        [created_at] bigint NOT NULL,
        [updated_at] bigint NULL,
        CONSTRAINT [PK_ad_performance_daily] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ad_performance_daily_ad_campaign_campaign_id] FOREIGN KEY ([campaign_id]) REFERENCES [ad_campaign] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_product_basic_info_property_id] ON [product_basic_info] ([property_id]) WHERE [property_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_leads_ad_campaign_id] ON [leads] ([ad_campaign_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_leads_meta_leadgen_id] ON [leads] ([meta_leadgen_id]) WHERE [meta_leadgen_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ad_campaign_meta_ad_id] ON [ad_campaign] ([meta_ad_id]) WHERE [meta_ad_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_ad_campaign_product_id] ON [ad_campaign] ([product_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_ad_campaign_request_id] ON [ad_campaign] ([request_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_ad_campaign_status] ON [ad_campaign] ([status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ad_performance_daily_campaign_id_date] ON [ad_performance_daily] ([campaign_id], [date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_media_edit_task_assignee_id_status] ON [media_edit_task] ([assignee_id], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_media_edit_task_request_id_kind] ON [media_edit_task] ([request_id], [kind]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_media_request_assignee_id] ON [media_request] ([assignee_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_media_request_follow_up_id] ON [media_request] ([follow_up_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_media_request_product_id_open] ON [media_request] ([product_id]) WHERE [status] <> 8 AND [status] <> 90 AND [status] <> 91');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_media_request_requested_by] ON [media_request] ([requested_by]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_media_request_status_scheduled_date] ON [media_request] ([status], [scheduled_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    CREATE INDEX [IX_media_request_log_request_id_created_at] ON [media_request_log] ([request_id], [created_at]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    ALTER TABLE [leads] ADD CONSTRAINT [FK_leads_ad_campaign_ad_campaign_id] FOREIGN KEY ([ad_campaign_id]) REFERENCES [ad_campaign] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019202544_AddMediaWorkflow'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261019202544_AddMediaWorkflow', N'8.0.19');
END;
GO

COMMIT;
GO

