-- Additive upgrade for existing SQL Server databases. Run inside a transaction.
-- Existing Users, Camps, CampSessions and Registrations are left intact.
DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock
    @Resource = N'CampRegistration.RegistrationEvents.Initialization',
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 60000;
IF @lockResult < 0
    THROW 51000, N'無法取得報名歷程初始化鎖定，請稍後重新啟動網站。', 1;

IF OBJECT_ID(N'dbo.RegistrationEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegistrationEvents (
        EventId bigint NOT NULL IDENTITY,
        RegistrationId int NOT NULL,
        ActorUserId int NULL,
        ActorName nvarchar(50) NOT NULL,
        ActorRole nvarchar(20) NOT NULL,
        EventType nvarchar(30) NOT NULL,
        OccurredAtUtc datetimeoffset NOT NULL,
        PreviousStatus nvarchar(20) NULL,
        NewStatus nvarchar(20) NOT NULL,
        BeforeContactName nvarchar(50) NULL,
        BeforeContactPhone nvarchar(20) NULL,
        BeforeContactEmail nvarchar(100) NULL,
        ContactName nvarchar(50) NOT NULL,
        ContactPhone nvarchar(20) NOT NULL,
        ContactEmail nvarchar(100) NOT NULL,
        CampName nvarchar(100) NOT NULL,
        CampLocation nvarchar(100) NOT NULL,
        ActivityDate datetime2 NOT NULL,
        Note nvarchar(500) NULL,
        CONSTRAINT PK_RegistrationEvents PRIMARY KEY (EventId),
        CONSTRAINT FK_RegistrationEvents_Registrations_RegistrationId
            FOREIGN KEY (RegistrationId) REFERENCES dbo.Registrations (RegistrationId),
        CONSTRAINT FK_RegistrationEvents_Users_ActorUserId
            FOREIGN KEY (ActorUserId) REFERENCES dbo.Users (UserId)
    );
    CREATE INDEX IX_RegistrationEvents_ActorUserId ON dbo.RegistrationEvents (ActorUserId);
    CREATE INDEX IX_RegistrationEvents_RegistrationId_EventId ON dbo.RegistrationEvents (RegistrationId, EventId);
    CREATE UNIQUE INDEX UX_RegistrationEvents_LegacySnapshot ON dbo.RegistrationEvents (RegistrationId)
        WHERE EventType = 'LegacySnapshot';
END;
