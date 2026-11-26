using EPassportReader.Application.DTOs;
using Xunit;

namespace EPassportReader.UnitTests.Application;

public class ApiResponseTests
{
    [Fact]
    public void Ok_SetsSuccessTrueAndData_NoError()
    {
        var response = ApiResponse<string>.Ok("payload");

        Assert.True(response.Success);
        Assert.Equal("payload", response.Data);
        Assert.Null(response.Error);
    }

    [Fact]
    public void Fail_SetsSuccessFalseAndError_NoData()
    {
        var error = new ApiErrorDto { Code = "SOME_CODE", Message = "Something went wrong." };

        var response = ApiResponse<string>.Fail(error);

        Assert.False(response.Success);
        Assert.Null(response.Data);
        Assert.Same(error, response.Error);
    }
}
