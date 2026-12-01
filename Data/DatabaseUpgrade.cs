using Microsoft.EntityFrameworkCore;
namespace TheLearningParadise.Data;

/// <summary>
/// Brings an EXISTING database up to the current model without dropping anything.
/// Every statement is idempotent ("if missing, add"), so it is safe to run on every start.
/// A brand-new database is created from the EF model instead, and these statements then do nothing.
/// </summary>
public static class DatabaseUpgrade
{
    private static readonly string[] Statements =
    {
        // ---- Users: profile picture and bio
        "IF COL_LENGTH(N'dbo.Users', N'ProfilePictureUrl') IS NULL ALTER TABLE dbo.Users ADD ProfilePictureUrl nvarchar(300) NULL;",
        "IF COL_LENGTH(N'dbo.Users', N'Bio') IS NULL ALTER TABLE dbo.Users ADD Bio nvarchar(300) NULL;",

        // ---- ForumPosts: shared resource preview
        "IF COL_LENGTH(N'dbo.ForumPosts', N'ResourceUrl') IS NULL ALTER TABLE dbo.ForumPosts ADD ResourceUrl nvarchar(500) NULL;",
        "IF COL_LENGTH(N'dbo.ForumPosts', N'ResourceType') IS NULL ALTER TABLE dbo.ForumPosts ADD ResourceType nvarchar(40) NULL;",
        "IF COL_LENGTH(N'dbo.ForumPosts', N'ResourceTitle') IS NULL ALTER TABLE dbo.ForumPosts ADD ResourceTitle nvarchar(200) NULL;",
        "IF COL_LENGTH(N'dbo.ForumPosts', N'ResourceThumbnailUrl') IS NULL ALTER TABLE dbo.ForumPosts ADD ResourceThumbnailUrl nvarchar(500) NULL;",
        "IF COL_LENGTH(N'dbo.ForumPosts', N'ResourceSource') IS NULL ALTER TABLE dbo.ForumPosts ADD ResourceSource nvarchar(200) NULL;",

        // ---- ForumReplies
        @"IF OBJECT_ID(N'dbo.ForumReplies', N'U') IS NULL
CREATE TABLE dbo.ForumReplies (
    Id int IDENTITY(1,1) NOT NULL,
    PostId int NOT NULL,
    UserId int NOT NULL,
    ParentReplyId int NULL,
    Body nvarchar(1500) NOT NULL,
    CreatedAt datetime2 NOT NULL,
    CONSTRAINT PK_ForumReplies PRIMARY KEY (Id),
    CONSTRAINT FK_ForumReplies_ForumPosts_PostId FOREIGN KEY (PostId) REFERENCES dbo.ForumPosts (Id) ON DELETE CASCADE,
    CONSTRAINT FK_ForumReplies_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users (Id),
    CONSTRAINT FK_ForumReplies_ForumReplies_ParentReplyId FOREIGN KEY (ParentReplyId) REFERENCES dbo.ForumReplies (Id)
);",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ForumReplies_PostId_CreatedAt' AND object_id = OBJECT_ID(N'dbo.ForumReplies')) CREATE INDEX IX_ForumReplies_PostId_CreatedAt ON dbo.ForumReplies (PostId, CreatedAt);",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ForumReplies_UserId' AND object_id = OBJECT_ID(N'dbo.ForumReplies')) CREATE INDEX IX_ForumReplies_UserId ON dbo.ForumReplies (UserId);",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ForumReplies_ParentReplyId' AND object_id = OBJECT_ID(N'dbo.ForumReplies')) CREATE INDEX IX_ForumReplies_ParentReplyId ON dbo.ForumReplies (ParentReplyId);",

        // ---- ForumReactions (likes / dislikes)
        @"IF OBJECT_ID(N'dbo.ForumReactions', N'U') IS NULL
CREATE TABLE dbo.ForumReactions (
    Id int IDENTITY(1,1) NOT NULL,
    UserId int NOT NULL,
    TargetType nvarchar(10) NOT NULL,
    TargetId int NOT NULL,
    Value int NOT NULL,
    CreatedAt datetime2 NOT NULL,
    CONSTRAINT PK_ForumReactions PRIMARY KEY (Id),
    CONSTRAINT FK_ForumReactions_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users (Id) ON DELETE CASCADE
);",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ForumReactions_UserId_TargetType_TargetId' AND object_id = OBJECT_ID(N'dbo.ForumReactions')) CREATE UNIQUE INDEX IX_ForumReactions_UserId_TargetType_TargetId ON dbo.ForumReactions (UserId, TargetType, TargetId);",

        // ---- PaymentSettings (bank QR + details)
        @"IF OBJECT_ID(N'dbo.PaymentSettings', N'U') IS NULL
CREATE TABLE dbo.PaymentSettings (
    Id int IDENTITY(1,1) NOT NULL,
    BankName nvarchar(120) NULL,
    AccountName nvarchar(120) NULL,
    AccountNumber nvarchar(60) NULL,
    QrImageUrl nvarchar(300) NULL,
    Instructions nvarchar(800) NULL,
    UpdatedAt datetime2 NOT NULL,
    CONSTRAINT PK_PaymentSettings PRIMARY KEY (Id)
);",
    };

    public static async Task ApplyAsync(AppDbContext db)
    {
        foreach (var sql in Statements)
        {
            await db.Database.ExecuteSqlRawAsync(sql);
        }
    }
}
