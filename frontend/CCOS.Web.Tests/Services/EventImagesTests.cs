using CCOS.Web.Services;

namespace CCOS.Web.Tests.Services;

/// <summary>Which banner an event gets from its name.</summary>
public class EventImagesTests
{
    // ---------- Each sample event gets its banner ----------

    [Theory]
    [InlineData("Capture the Flag Night", "~/Images/Events/capture-the-flag.svg")]
    [InlineData("Intro to Linux Workshop", "~/Images/Events/linux-workshop.svg")]
    [InlineData("Members-only Hackathon", "~/Images/Events/hackathon.svg")]
    [InlineData("Resume and LinkedIn Night", "~/Images/Events/career-night.svg")]
    public void For_SampleEvent_ReturnsItsBanner(string eventName, string expectedPath)
    {
        EventImage banner = EventImages.For(eventName);

        Assert.Equal(expectedPath, banner.Path);
        Assert.False(string.IsNullOrWhiteSpace(banner.AltText));
    }

    // ---------- Fallback ----------

    [Theory]
    [InlineData("Pizza Social")]
    [InlineData("")]
    [InlineData(null)]
    public void For_NoMatchingWord_ReturnsTheClubMeetupBanner(string? eventName)
    {
        // Every event shows a banner, never the empty placeholder.
        Assert.Equal(EventImages.ClubMeetup, EventImages.For(eventName));
    }

    [Fact]
    public void For_ClubName_DoesNotCountAsASecurityEvent()
    {
        // "Cyber" is in the club's own name, so it must not pull in the CTF banner.
        Assert.Equal(EventImages.ClubMeetup, EventImages.For("Cyber Cougars Kickoff"));
    }

    [Fact]
    public void For_TwoMatches_FirstRuleWins()
    {
        // The CTF rule is checked before the workshop rule on purpose.
        Assert.Equal(EventImages.CaptureTheFlag, EventImages.For("Linux CTF"));
    }

    [Fact]
    public void For_DifferentCase_StillMatches()
    {
        Assert.Equal(EventImages.Hackathon, EventImages.For("SPRING HACKATHON"));
    }

    // ---------- Files exist ----------

    [Fact]
    public void EveryBanner_FileIsInWwwroot()
    {
        // A typo in a path would show a broken image, so check each file is really there.
        EventImage[] banners =
        [
            EventImages.CaptureTheFlag, EventImages.Workshop, EventImages.Hackathon,
            EventImages.CareerNight, EventImages.ClubMeetup, EventImages.ClubNews,
        ];
        string wwwroot = FindWwwroot();

        foreach (EventImage banner in banners)
        {
            string file = Path.Combine(wwwroot, banner.Path.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(file), $"Missing banner file: {banner.Path}");
        }
    }

    /// <summary>Walks up from the test output folder to the site's wwwroot.</summary>
    private static string FindWwwroot()
    {
        string? folder = AppContext.BaseDirectory;

        while (folder is not null)
        {
            string candidate = Path.Combine(folder, "CCOS.Web", "wwwroot");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            folder = Directory.GetParent(folder.TrimEnd(Path.DirectorySeparatorChar))?.FullName;
        }

        throw new DirectoryNotFoundException("Couldn't find CCOS.Web/wwwroot above the test folder.");
    }
}
