-- ServerOps Dashboard Database Schema
-- SQL Server with T-SQL stored procedures for metrics aggregation and alerting

-- ============================================================================
-- Tables
-- ============================================================================

CREATE TABLE Servers (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Hostname NVARCHAR(255) NOT NULL,
    Description NVARCHAR(500) NULL,
    Location NVARCHAR(50) NOT NULL,
    RegisteredAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    LastSeenAt DATETIME2 NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE SystemMetrics (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ServerId INT NOT NULL FOREIGN KEY REFERENCES Servers(Id),
    Timestamp DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CpuUsagePercent DECIMAL(5,2) NOT NULL,
    MemoryUsedMb DECIMAL(10,2) NOT NULL,
    MemoryTotalMb DECIMAL(10,2) NOT NULL,
    DiskUsedGb DECIMAL(10,2) NOT NULL,
    DiskTotalGb DECIMAL(10,2) NOT NULL,
    NetworkBytesReceived BIGINT NOT NULL DEFAULT 0,
    NetworkBytesSent BIGINT NOT NULL DEFAULT 0,
    UptimeSeconds BIGINT NOT NULL,
    LoadAverage1 INT NOT NULL,
    LoadAverage5 INT NOT NULL,
    LoadAverage15 INT NOT NULL,
    INDEX IX_SystemMetrics_ServerId_Timestamp (ServerId, Timestamp DESC)
);

CREATE TABLE ServiceStatus (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ServerId INT NOT NULL FOREIGN KEY REFERENCES Servers(Id),
    ServiceName NVARCHAR(255) NOT NULL,
    DisplayName NVARCHAR(500) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    State NVARCHAR(50) NOT NULL,
    StartedAt DATETIME2 NULL,
    LastExitAt DATETIME2 NULL,
    RestartCount INT NULL,
    CollectedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    INDEX IX_ServiceStatus_ServerId_CollectedAt (ServerId, CollectedAt DESC)
);

CREATE TABLE ContainerStatus (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ServerId INT NOT NULL FOREIGN KEY REFERENCES Servers(Id),
    ContainerId NVARCHAR(128) NOT NULL,
    Name NVARCHAR(255) NOT NULL,
    Image NVARCHAR(500) NOT NULL,
    Status NVARCHAR(100) NOT NULL,
    State NVARCHAR(50) NOT NULL,
    StartedAt DATETIME2 NULL,
    CollectedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    INDEX IX_ContainerStatus_ServerId_CollectedAt (ServerId, CollectedAt DESC)
);

CREATE TABLE SecurityAudits (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ServerId INT NOT NULL FOREIGN KEY REFERENCES Servers(Id),
    CheckName NVARCHAR(255) NOT NULL,
    Category NVARCHAR(100) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    Details NVARCHAR(MAX) NOT NULL,
    CheckedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    INDEX IX_SecurityAudits_ServerId_CheckedAt (ServerId, CheckedAt DESC)
);

CREATE TABLE Alerts (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ServerId INT NULL FOREIGN KEY REFERENCES Servers(Id),
    Severity NVARCHAR(50) NOT NULL,
    Title NVARCHAR(500) NOT NULL,
    Message NVARCHAR(MAX) NOT NULL,
    Source NVARCHAR(100) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    AcknowledgedAt DATETIME2 NULL,
    IsResolved BIT NOT NULL DEFAULT 0,
    INDEX IX_Alerts_CreatedAt (CreatedAt DESC),
    INDEX IX_Alerts_ServerId_IsResolved (ServerId, IsResolved)
);

-- ============================================================================
-- Stored Procedures
-- ============================================================================

GO
CREATE PROCEDURE sp_RegisterServer
    @Name NVARCHAR(100),
    @Hostname NVARCHAR(255),
    @Location NVARCHAR(50),
    @Description NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    MERGE Servers WITH (HOLDLOCK) AS target
    USING (SELECT @Name AS Name) AS source
    ON target.Name = source.Name
    WHEN MATCHED THEN
        UPDATE SET 
            Hostname = @Hostname,
            Location = @Location,
            Description = @Description,
            LastSeenAt = SYSUTCDATETIME(),
            IsActive = 1
    WHEN NOT MATCHED THEN
        INSERT (Name, Hostname, Location, Description, RegisteredAt, LastSeenAt, IsActive)
        VALUES (@Name, @Hostname, @Location, @Description, SYSUTCDATETIME(), SYSUTCDATETIME(), 1);
    
    SELECT Id, Name FROM Servers WHERE Name = @Name;
END
GO

GO
CREATE PROCEDURE sp_InsertSystemMetrics
    @ServerName NVARCHAR(100),
    @CpuUsagePercent DECIMAL(5,2),
    @MemoryUsedMb DECIMAL(10,2),
    @MemoryTotalMb DECIMAL(10,2),
    @DiskUsedGb DECIMAL(10,2),
    @DiskTotalGb DECIMAL(10,2),
    @NetworkBytesReceived BIGINT,
    @NetworkBytesSent BIGINT,
    @UptimeSeconds BIGINT,
    @LoadAverage1 INT,
    @LoadAverage5 INT,
    @LoadAverage15 INT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @ServerId INT;
    SELECT @ServerId = Id FROM Servers WHERE Name = @ServerName;
    
    IF @ServerId IS NULL
    BEGIN
        RAISERROR('Server not found: %s', 16, 1, @ServerName);
        RETURN;
    END
    
    INSERT INTO SystemMetrics (
        ServerId, Timestamp, CpuUsagePercent, MemoryUsedMb, MemoryTotalMb,
        DiskUsedGb, DiskTotalGb, NetworkBytesReceived, NetworkBytesSent,
        UptimeSeconds, LoadAverage1, LoadAverage5, LoadAverage15
    )
    VALUES (
        @ServerId, SYSUTCDATETIME(), @CpuUsagePercent, @MemoryUsedMb, @MemoryTotalMb,
        @DiskUsedGb, @DiskTotalGb, @NetworkBytesReceived, @NetworkBytesSent,
        @UptimeSeconds, @LoadAverage1, @LoadAverage5, @LoadAverage15
    );
    
    -- Update last seen
    UPDATE Servers SET LastSeenAt = SYSUTCDATETIME() WHERE Id = @ServerId;
END
GO

GO
CREATE PROCEDURE sp_GetLatestMetrics
    @ServerName NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @ServerId INT;
    SELECT @ServerId = Id FROM Servers WHERE Name = @ServerName;
    
    IF @ServerId IS NULL RETURN;
    
    SELECT TOP 1
        m.Timestamp,
        m.CpuUsagePercent,
        m.MemoryUsedMb,
        m.MemoryTotalMb,
        m.DiskUsedGb,
        m.DiskTotalGb,
        m.NetworkBytesReceived,
        m.NetworkBytesSent,
        m.UptimeSeconds,
        m.LoadAverage1,
        m.LoadAverage5,
        m.LoadAverage15
    FROM SystemMetrics m
    WHERE m.ServerId = @ServerId
    ORDER BY m.Timestamp DESC;
END
GO

GO
CREATE PROCEDURE sp_GetMetricsHistory
    @ServerName NVARCHAR(100),
    @HoursBack INT = 24
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @ServerId INT;
    SELECT @ServerId = Id FROM Servers WHERE Name = @ServerName;
    
    IF @ServerId IS NULL RETURN;
    
    SELECT
        m.Timestamp,
        m.CpuUsagePercent,
        m.MemoryUsedMb,
        m.MemoryTotalMb,
        m.DiskUsedGb,
        m.DiskTotalGb,
        m.LoadAverage1,
        m.LoadAverage5,
        m.LoadAverage15
    FROM SystemMetrics m
    WHERE m.ServerId = @ServerId
      AND m.Timestamp >= DATEADD(HOUR, -@HoursBack, SYSUTCDATETIME())
    ORDER BY m.Timestamp ASC;
END
GO

GO
CREATE PROCEDURE sp_CheckThresholdAlerts
    @ServerName NVARCHAR(100),
    @CpuThreshold DECIMAL(5,2) = 90.0,
    @MemoryThresholdPercent DECIMAL(5,2) = 95.0,
    @DiskThresholdPercent DECIMAL(5,2) = 90.0
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @ServerId INT;
    SELECT @ServerId = Id FROM Servers WHERE Name = @ServerName;
    
    IF @ServerId IS NULL RETURN;
    
    -- Get latest metrics
    DECLARE @Cpu DECIMAL(5,2), @MemUsed DECIMAL(10,2), @MemTotal DECIMAL(10,2);
    DECLARE @DiskUsed DECIMAL(10,2), @DiskTotal DECIMAL(10,2);
    
    SELECT TOP 1
        @Cpu = CpuUsagePercent,
        @MemUsed = MemoryUsedMb,
        @MemTotal = MemoryTotalMb,
        @DiskUsed = DiskUsedGb,
        @DiskTotal = DiskTotalGb
    FROM SystemMetrics
    WHERE ServerId = @ServerId
    ORDER BY Timestamp DESC;
    
    -- CPU threshold
    IF @Cpu > @CpuThreshold
    BEGIN
        INSERT INTO Alerts (ServerId, Severity, Title, Message, Source, CreatedAt)
        VALUES (
            @ServerId,
            'warning',
            'High CPU Usage',
            CONCAT('CPU usage is at ', @Cpu, '% (threshold: ', @CpuThreshold, '%)'),
            'metric',
            SYSUTCDATETIME()
        );
    END
    
    -- Memory threshold
    IF @MemTotal > 0 AND (@MemUsed / @MemTotal * 100) > @MemoryThresholdPercent
    BEGIN
        DECLARE @MemPercent DECIMAL(5,2) = @MemUsed / @MemTotal * 100;
        INSERT INTO Alerts (ServerId, Severity, Title, Message, Source, CreatedAt)
        VALUES (
            @ServerId,
            'warning',
            'High Memory Usage',
            CONCAT('Memory usage is at ', @MemPercent, '% (threshold: ', @MemoryThresholdPercent, '%)'),
            'metric',
            SYSUTCDATETIME()
        );
    END
    
    -- Disk threshold
    IF @DiskTotal > 0 AND (@DiskUsed / @DiskTotal * 100) > @DiskThresholdPercent
    BEGIN
        DECLARE @DiskPercent DECIMAL(5,2) = @DiskUsed / @DiskTotal * 100;
        INSERT INTO Alerts (ServerId, Severity, Title, Message, Source, CreatedAt)
        VALUES (
            @ServerId,
            'critical',
            'High Disk Usage',
            CONCAT('Disk usage is at ', @DiskPercent, '% (threshold: ', @DiskThresholdPercent, '%)'),
            'metric',
            SYSUTCDATETIME()
        );
    END
END
GO

GO
CREATE PROCEDURE sp_GetActiveAlerts
    @ServerName NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    IF @ServerName IS NULL
    BEGIN
        SELECT 
            a.Id,
            s.Name AS ServerName,
            a.Severity,
            a.Title,
            a.Message,
            a.Source,
            a.CreatedAt
        FROM Alerts a
        LEFT JOIN Servers s ON a.ServerId = s.Id
        WHERE a.IsResolved = 0
        ORDER BY a.CreatedAt DESC;
    END
    ELSE
    BEGIN
        DECLARE @ServerId INT;
        SELECT @ServerId = Id FROM Servers WHERE Name = @ServerName;
        
        SELECT 
            a.Id,
            s.Name AS ServerName,
            a.Severity,
            a.Title,
            a.Message,
            a.Source,
            a.CreatedAt
        FROM Alerts a
        LEFT JOIN Servers s ON a.ServerId = s.Id
        WHERE a.IsResolved = 0
          AND a.ServerId = @ServerId
        ORDER BY a.CreatedAt DESC;
    END
END
GO

GO
CREATE PROCEDURE sp_AcknowledgeAlert
    @AlertId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    
    UPDATE Alerts
    SET AcknowledgedAt = SYSUTCDATETIME()
    WHERE Id = @AlertId AND AcknowledgedAt IS NULL;
END
GO

GO
CREATE PROCEDURE sp_ResolveAlert
    @AlertId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    
    UPDATE Alerts
    SET IsResolved = 1
    WHERE Id = @AlertId;
END
GO

GO
CREATE PROCEDURE sp_GetServiceStatus
    @ServerName NVARCHAR(100),
    @StatusFilter NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @ServerId INT;
    SELECT @ServerId = Id FROM Servers WHERE Name = @ServerName;
    
    IF @ServerId IS NULL RETURN;
    
    -- Get latest status for each service
    SELECT 
        ss.ServiceName,
        ss.DisplayName,
        ss.Status,
        ss.State,
        ss.StartedAt,
        ss.LastExitAt,
        ss.RestartCount,
        ss.CollectedAt
    FROM ServiceStatus ss
    INNER JOIN (
        SELECT ServiceName, MAX(CollectedAt) AS MaxCollected
        FROM ServiceStatus
        WHERE ServerId = @ServerId
        GROUP BY ServiceName
    ) latest ON ss.ServiceName = latest.ServiceName 
            AND ss.CollectedAt = latest.MaxCollected
    WHERE ss.ServerId = @ServerId
      AND (@StatusFilter IS NULL OR ss.Status = @StatusFilter)
    ORDER BY ss.ServiceName;
END
GO

GO
CREATE PROCEDURE sp_CleanupOldMetrics
    @DaysToKeep INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    
    DELETE FROM SystemMetrics
    WHERE Timestamp < DATEADD(DAY, -@DaysToKeep, SYSUTCDATETIME());
    
    DELETE FROM ServiceStatus
    WHERE CollectedAt < DATEADD(DAY, -@DaysToKeep, SYSUTCDATETIME());
    
    DELETE FROM ContainerStatus
    WHERE CollectedAt < DATEADD(DAY, -@DaysToKeep, SYSUTCDATETIME());
END
GO

PRINT 'ServerOps Dashboard schema created successfully.';
