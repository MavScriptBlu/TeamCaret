namespace CCOS.Web.Services;

/// <summary>
/// One event banner the website can show: where the file lives under wwwroot and what it shows
/// (the alt text for screen readers).
/// </summary>
/// <param name="Path">The file's path from the site root, like "~/Images/Events/hackathon.svg".</param>
/// <param name="AltText">What the banner shows, read out by screen readers.</param>
public sealed record EventImage(string Path, string AltText);

/// <summary>
/// Picks the banner for an event from its name, the same way ProductPhotos picks merch photos.
/// The database doesn't keep images yet, so "Capture the Flag Night" gets the flag banner.
/// Unlike merch, every event gets a banner: no match falls back to the club meetup one.
/// To use a real photo later, drop it in wwwroot/Images/Events and point a rule at it.
/// </summary>
public static class EventImages
{
    // ---------- The banner files ----------
    // All of these live in wwwroot/Images/Events.

    /// <summary>A flag with a lock on it, for CTF and security events.</summary>
    public static readonly EventImage CaptureTheFlag = new("~/Images/Events/capture-the-flag.svg", "Illustration of a maroon flag with a gold lock on it");

    /// <summary>A terminal window, for Linux and hands-on workshops.</summary>
    public static readonly EventImage Workshop = new("~/Images/Events/linux-workshop.svg", "Illustration of a terminal window with commands typed in");

    /// <summary>A laptop full of code, for hackathons and build nights.</summary>
    public static readonly EventImage Hackathon = new("~/Images/Events/hackathon.svg", "Illustration of a laptop full of code next to a lightning bolt");

    /// <summary>A resume and a briefcase, for career and resume nights.</summary>
    public static readonly EventImage CareerNight = new("~/Images/Events/career-night.svg", "Illustration of a resume with check marks and a briefcase");

    /// <summary>Three club members talking. Used when no rule matches.</summary>
    public static readonly EventImage ClubMeetup = new("~/Images/Events/club-meetup.svg", "Illustration of three Cyber Cougars members talking");

    /// <summary>A megaphone, for the News cards on the Events page.</summary>
    public static readonly EventImage ClubNews = new("~/Images/Events/club-news.svg", "Illustration of a megaphone");

    // ---------- Name words to banners ----------
    // Checked top to bottom and the first match wins, so a "Linux CTF" gets the flag.
    private static readonly BannerRule[] Rules =
    [
        new BannerRule(["ctf", "flag", "capture", "security", "hacking", "pentest"], CaptureTheFlag),
        new BannerRule(["hackathon", "hack", "build", "jam", "coding", "code"], Hackathon),
        new BannerRule(["resume", "linkedin", "career", "careers", "interview", "job", "jobs", "networking"], CareerNight),
        new BannerRule(["linux", "terminal", "bash", "shell", "command", "workshop", "lab", "labs"], Workshop),
    ];

    /// <summary>
    /// The banner for an event. Never null: an event with no matching word gets the club meetup banner.
    /// </summary>
    /// <param name="eventName">The event name, like "Intro to Linux Workshop".</param>
    public static EventImage For(string? eventName)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            return ClubMeetup;
        }

        HashSet<string> nameWords = ProductPhotos.SplitIntoWords(eventName);

        BannerRule? matchingRule = Array.Find(Rules, rule => Array.Exists(rule.Words, word => nameWords.Contains(word)));

        return matchingRule?.Image ?? ClubMeetup;
    }

    /// <summary>One line of the lookup: if the name has any of these words, use this banner.</summary>
    /// <param name="Words">Lowercase words to look for in the event name.</param>
    /// <param name="Image">The banner to use.</param>
    private sealed record BannerRule(string[] Words, EventImage Image);
}
