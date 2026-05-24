using CommunityToolkit.Mvvm.Messaging.Messages;
using Movieverse.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Movieverse.Messages;

public record FavoriteListChangedMessage { }

public record HistoryChangedMessage(MediaType Type);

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
