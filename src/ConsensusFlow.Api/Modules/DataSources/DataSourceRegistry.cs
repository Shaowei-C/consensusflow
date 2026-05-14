using System;
using System.ComponentModel.DataAnnotations;

namespace ConsensusFlow.Api.Modules.DataSources;

public class DataSourceRegistry
{
    [Key]
    [MaxLength(100)]
    public string Id { get; set; } = string.Empty;
    
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;
    
    [MaxLength(50)]
    public string Type { get; set; } = string.Empty;
    
    public string SourceConfigJson { get; set; } = "{}";
    
    public string OutputSchemaJson { get; set; } = "{}";
    
    public string ParamsJson { get; set; } = "{}";
    
    [MaxLength(100)]
    public string? DependsOn { get; set; }
    
    public int CacheTtlSec { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [MaxLength(50)]
    public string CreatedBy { get; set; } = "System";
}
