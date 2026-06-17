namespace SocLite.Api.Domain;

// Enums do domínio. Persistidos como string no PostgreSQL (ver ADR-005).

public enum AssetType
{
    Server,
    Workstation,
    Application,
    Database,
    Firewall,
    Router,
    Other
}

public enum Criticality
{
    Low,
    Medium,
    High,
    Critical
}

public enum EventType
{
    LoginFailed,
    LoginSuccess,
    AdminLogin,
    AdminUserCreated,
    AccessDenied,
    ServiceStopped,
    MalwareDetected,
    LargeDataTransfer
}

public enum Severity
{
    Low,
    Medium,
    High,
    Critical
}

public enum AlertStatus
{
    Open,
    InAnalysis,
    Contained,
    Resolved,
    FalsePositive
}
