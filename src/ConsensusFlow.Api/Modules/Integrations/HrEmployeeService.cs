using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace ConsensusFlow.Api.Modules.Integrations;

public interface IHrEmployeeService
{
    Task<string?> GetEmployeeZoomEmailAsync(string employeeName, CancellationToken cancellationToken = default);
    Task<Dictionary<string, string>> GetEmployeeZoomEmailsAsync(IEnumerable<string> employeeNames, CancellationToken cancellationToken = default);
}

public sealed class HrEmployeeService(IConfiguration configuration, ILogger<HrEmployeeService> logger) : IHrEmployeeService
{
    private readonly string _connectionString = configuration.GetConnectionString("SecureDb")
        ?? throw new InvalidOperationException("SecureDb connection string is not configured.");

    public async Task<string?> GetEmployeeZoomEmailAsync(string employeeName, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            // 根據您的提示，我們從 secure.dbo.SYS_ZM_EMP 取出 Email。雖然表內有 ZMID 與 user_jid，
            // 但 Zoom 的 /members 與 /messages API 的 at_contact 預設接受帳號 Email。
            // 若後續測試發現需使用 user_jid，可直接在此替換。
            var query = "SELECT TOP 1 Email FROM secure.dbo.SYS_ZM_EMP WHERE EmpName = @EmpName";
            var result = await connection.QueryFirstOrDefaultAsync<string>(query, new { EmpName = employeeName });
            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "查詢 HR_EMPLOYEE 失敗 (EmpName: {EmpName})", employeeName);
            return null;
        }
    }

    public async Task<Dictionary<string, string>> GetEmployeeZoomEmailsAsync(IEnumerable<string> employeeNames, CancellationToken cancellationToken = default)
    {
        var names = employeeNames.Distinct().ToList();
        if (names.Count == 0) return new Dictionary<string, string>();

        try
        {
            using var connection = new SqlConnection(_connectionString);
            var query = "SELECT EmpName, Email FROM secure.dbo.SYS_ZM_EMP WHERE EmpName IN @Names";
            var results = await connection.QueryAsync<(string EmpName, string Email)>(query, new { Names = names });
            
            return results.ToDictionary(x => x.EmpName, x => x.Email);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "批量查詢 HR_EMPLOYEE 失敗");
            return new Dictionary<string, string>();
        }
    }
}
