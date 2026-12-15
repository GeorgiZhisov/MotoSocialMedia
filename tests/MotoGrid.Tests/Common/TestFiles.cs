using Microsoft.AspNetCore.Http;

namespace MotoGrid.Tests.Common;

public static class TestFiles
{
    public static IFormFile Create(string fileName, int size = 10)
    {
        var stream = new MemoryStream(new byte[size]);
        return new FormFile(stream, 0, size, "file", fileName);
    }
}
