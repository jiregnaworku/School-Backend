namespace SchoolBackend.Dtos;

public class RegistrarAcademicYearsDto
{
    public string? AcademicYear { get; set; }
    public List<string> AcademicYears { get; set; } = new();
}

public class RegistrarDashboardDto
{
    public string? AcademicYear { get; set; }
    public string? CurrentAcademicYear { get; set; }
    public List<string> AcademicYears { get; set; } = new();
    public int TotalStudents { get; set; }
    public int NewAdmissions { get; set; }
    public int PendingRegistrations { get; set; }
    public int ClassSectionCount { get; set; }
    public int UnassignedStudents { get; set; }
    public int RecentRegistrationCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public List<RegistrarTrendPointDto> RegistrationTrend { get; set; } = new();
    public List<RegistrarGradeCountDto> GradeDistribution { get; set; } = new();
    public List<RegistrarRegistrationDto> RecentRegistrations { get; set; } = new();
}

public class RegistrarTrendPointDto
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class RegistrarGradeCountDto
{
    public string Grade { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class RegistrarRegistrationDto
{
    public string Id { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string? Grade { get; set; }
    public string? Section { get; set; }
    public DateTime RegisteredAt { get; set; }
    public string Status { get; set; } = string.Empty;
}
