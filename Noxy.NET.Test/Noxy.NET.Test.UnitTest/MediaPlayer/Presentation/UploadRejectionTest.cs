using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class UploadRejectionTest
{
    [Fact]
    public void Message_OfNoFile_IsEmpty()
    {
        Assert.Equal(string.Empty, new UploadRejection([]).Message);
    }

    [Fact]
    public void Message_OfOneFile_NamesIt_AndSaysWhy()
    {
        Assert.Equal("cover.jpg was skipped: incompatible file type.", new UploadRejection(["cover.jpg"]).Message);
    }

    [Theory]
    [InlineData(2, "a.txt, b.txt were skipped: incompatible file type.")]
    [InlineData(3, "a.txt, b.txt, c.txt were skipped: incompatible file type.")]
    public void Message_OfAFewFiles_NamesThemAll(int count, string expected)
    {
        Assert.Equal(expected, new UploadRejection([.. new[] { "a.txt", "b.txt", "c.txt" }.Take(count)]).Message);
    }

    [Fact]
    public void Message_OfMoreThanThreeFiles_NamesThreeAndCountsTheRest()
    {
        Assert.Equal("a.txt, b.txt, c.txt and 4 more were skipped: incompatible file type.", new UploadRejection(["a.txt", "b.txt", "c.txt", "d.txt", "e.txt", "f.txt", "g.txt"]).Message);
    }
}
