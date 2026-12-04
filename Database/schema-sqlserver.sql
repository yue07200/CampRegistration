CREATE TABLE [Camps] (
    [CampId] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(4000) NOT NULL,
    [Location] nvarchar(100) NOT NULL,
    [IsPublished] bit NOT NULL,
    [Version] int NOT NULL,
    CONSTRAINT [PK_Camps] PRIMARY KEY ([CampId])
);
GO


CREATE TABLE [Users] (
    [UserId] int NOT NULL IDENTITY,
    [Name] nvarchar(50) NOT NULL,
    [Email] nvarchar(100) NOT NULL,
    [Phone] nvarchar(20) NOT NULL,
    [Role] nvarchar(20) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([UserId]),
    CONSTRAINT [CK_Users_Role] CHECK ([Role] IN ('Member', 'Admin'))
);
GO


CREATE TABLE [CampSessions] (
    [SessionId] int NOT NULL IDENTITY,
    [CampId] int NOT NULL,
    [ActivityDate] datetime2 NOT NULL,
    [RegistrationStart] datetime2 NOT NULL,
    [RegistrationEnd] datetime2 NOT NULL,
    [Capacity] int NOT NULL,
    [IsCancelled] bit NOT NULL,
    CONSTRAINT [PK_CampSessions] PRIMARY KEY ([SessionId]),
    CONSTRAINT [CK_Sessions_Capacity] CHECK ([Capacity] > 0),
    CONSTRAINT [CK_Sessions_Dates] CHECK ([RegistrationStart] <= [RegistrationEnd] AND [RegistrationEnd] <= [ActivityDate]),
    CONSTRAINT [FK_CampSessions_Camps_CampId] FOREIGN KEY ([CampId]) REFERENCES [Camps] ([CampId]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Registrations] (
    [RegistrationId] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [SessionId] int NOT NULL,
    [ContactName] nvarchar(50) NOT NULL,
    [ContactPhone] nvarchar(20) NOT NULL,
    [ContactEmail] nvarchar(100) NOT NULL,
    [RegisteredAt] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    CONSTRAINT [PK_Registrations] PRIMARY KEY ([RegistrationId]),
    CONSTRAINT [CK_Registrations_Status] CHECK ([Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled', 'SessionCancelled')),
    CONSTRAINT [FK_Registrations_CampSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [CampSessions] ([SessionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Registrations_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
);
GO


CREATE INDEX [IX_CampSessions_CampId] ON [CampSessions] ([CampId]);
GO


CREATE INDEX [IX_Registrations_SessionId] ON [Registrations] ([SessionId]);
GO


CREATE UNIQUE INDEX [UX_Registrations_Active] ON [Registrations] ([UserId], [SessionId]) WHERE [Status] IN ('Pending', 'Approved');
GO


CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
GO


