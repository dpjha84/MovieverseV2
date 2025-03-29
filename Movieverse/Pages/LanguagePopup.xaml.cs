using CommunityToolkit.Mvvm.Messaging.Messages;

namespace Movieverse.Pages;

public class Language
{
    public string Name { get; set; }
    public bool Selected { get; set; }
}

public class ImageQuality
{
    public string Name { get; set; }
    public bool Selected { get; set; }
}

public class Country
{
    public string Name { get; set; }
    public bool Selected { get; set; }
}

public class ChangeLanguageMessage : ValueChangedMessage<string>
{
    public ChangeLanguageMessage(string value) : base(value)
    {
    }
}

public class ChangeRegionMessage : ValueChangedMessage<string>
{
    public ChangeRegionMessage(string value) : base(value)
    {
    }
}

public class ImageQualityChangedMessage : ValueChangedMessage<string>
{
    public ImageQualityChangedMessage(string value) : base(value)
    {
    }
}