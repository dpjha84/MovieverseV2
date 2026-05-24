namespace Movieverse;

public static class AppConstants
{
    // ── TMDB Image Prefixes ───────────────────────────────────────────────────

    public static string TmdbImageBackdropPrefix = "https://image.tmdb.org/t/p/w780/";
    public static string TmdbImagePosterPrefix = "https://image.tmdb.org/t/p/w342/";
    public static string TmdbImageProfilePrefix = "https://image.tmdb.org/t/p/h632/";

    public static string TmdbImageBackdropPrefixHigh = "https://image.tmdb.org/t/p/original/";
    public static string TmdbImagePosterPrefixHigh = "https://image.tmdb.org/t/p/original/";
    public static string TmdbImageProfilePrefixHigh = "https://image.tmdb.org/t/p/original/";

    public static string TmdbImageBackdropPrefixLow = "https://image.tmdb.org/t/p/w300/";
    public static string TmdbImagePosterPrefixLow = "https://image.tmdb.org/t/p/w154/";
    public static string TmdbImageProfilePrefixLow = "https://image.tmdb.org/t/p/w185/";

    // ── Language maps ─────────────────────────────────────────────────────────
    // Full TMDB-supported language list (name → ISO 639-1 code)
    // null value for "All" means no language filter is applied to TMDB API calls

    public static readonly Dictionary<string, string> LanguageMap = new()
    {
        { "All",         null  },
        { "Arabic",      "ar"  },
        { "Bengali",     "bn"  },
        { "Chinese",     "zh"  },
        { "Danish",      "da"  },
        { "Dutch",       "nl"  },
        { "English",     "en"  },
        { "Finnish",     "fi"  },
        { "French",      "fr"  },
        { "German",      "de"  },
        { "Greek",       "el"  },
        { "Gujarati",    "gu"  },
        { "Hebrew",      "he"  },
        { "Hindi",       "hi"  },
        { "Hungarian",   "hu"  },
        { "Indonesian",  "id"  },
        { "Italian",     "it"  },
        { "Japanese",    "ja"  },
        { "Kannada",     "kn"  },
        { "Korean",      "ko"  },
        { "Malay",       "ms"  },
        { "Malayalam",   "ml"  },
        { "Marathi",     "mr"  },
        { "Nepali",      "ne"  },
        { "Norwegian",   "no"  },
        { "Odia",        "or"  },
        { "Panjabi",     "pa"  },
        { "Persian",     "fa"  },
        { "Polish",      "pl"  },
        { "Portuguese",  "pt"  },
        { "Romanian",    "ro"  },
        { "Russian",     "ru"  },
        { "Serbian",     "sr"  },
        { "Sinhala",     "si"  },
        { "Spanish",     "es"  },
        { "Swahili",     "sw"  },
        { "Swedish",     "sv"  },
        { "Tamil",       "ta"  },
        { "Telugu",      "te"  },
        { "Thai",        "th"  },
        { "Turkish",     "tr"  },
        { "Ukrainian",   "uk"  },
        { "Urdu",        "ur"  },
        { "Vietnamese",  "vi"  },
    };

    // Reverse map: ISO 639-1 code → display name
    public static readonly Dictionary<string, string> LanguageCodeToName =
        LanguageMap
            .Where(x => x.Value != null)
            .ToDictionary(x => x.Value, x => x.Key);

    // ── Country / Region maps ─────────────────────────────────────────────────
    // Full TMDB-supported country list (display name → ISO 3166-1 alpha-2 code)

    public static readonly Dictionary<string, string> CountryMap = new()
    {
        { "Argentina",      "AR" },
        { "Australia",      "AU" },
        { "Austria",        "AT" },
        { "Belgium",        "BE" },
        { "Bangladesh",     "BD" },
        { "Brazil",         "BR" },
        { "Canada",         "CA" },
        { "Chile",          "CL" },
        { "China",          "CN" },
        { "Colombia",       "CO" },
        { "Czech Republic", "CZ" },
        { "Denmark",        "DK" },
        { "Egypt",          "EG" },
        { "Finland",        "FI" },
        { "France",         "FR" },
        { "Germany",        "DE" },
        { "Greece",         "GR" },
        { "Hong Kong",      "HK" },
        { "Hungary",        "HU" },
        { "India",          "IN" },
        { "Indonesia",      "ID" },
        { "Ireland",        "IE" },
        { "Israel",         "IL" },
        { "Italy",          "IT" },
        { "Japan",          "JP" },
        { "Jordan",         "JO" },
        { "Kenya",          "KE" },
        { "Korea",          "KR" },
        { "Malaysia",       "MY" },
        { "Mexico",         "MX" },
        { "Nepal",          "NP" },
        { "Netherlands",    "NL" },
        { "New Zealand",    "NZ" },
        { "Nigeria",        "NG" },
        { "Norway",         "NO" },
        { "Pakistan",       "PK" },
        { "Philippines",    "PH" },
        { "Poland",         "PL" },
        { "Portugal",       "PT" },
        { "Romania",        "RO" },
        { "Russia",         "RU" },
        { "Saudi Arabia",   "SA" },
        { "Singapore",      "SG" },
        { "South Africa",   "ZA" },
        { "Spain",          "ES" },
        { "Sri Lanka",      "LK" },
        { "Sweden",         "SE" },
        { "Switzerland",    "CH" },
        { "Taiwan",         "TW" },
        { "Thailand",       "TH" },
        { "Turkey",         "TR" },
        { "Ukraine",        "UA" },
        { "United Arab Emirates", "AE" },
        { "United Kingdom", "GB" },
        { "United States",  "US" },
        { "Vietnam",        "VN" },
    };

    // Reverse map: ISO 3166-1 alpha-2 → display name
    public static readonly Dictionary<string, string> CountryCodeToName =
        CountryMap.ToDictionary(x => x.Value, x => x.Key);

    // ── Region → Default language mapping ─────────────────────────────────────
    // When user selects a region, this determines the auto-selected language.
    // Maps country display name → language display name (matching LanguageMap keys).
    // "All" means no language filter — used for multilingual markets.

    public static readonly Dictionary<string, string> RegionDefaultLanguage = new()
    {
        { "Argentina",      "Spanish"    },
        { "Australia",      "English"    },
        { "Austria",        "German"     },
        { "Belgium",        "All"        }, // multilingual: FR/NL/DE
        { "Bangladesh",     "Bengali"    },
        { "Brazil",         "Portuguese" },
        { "Canada",         "English"    },
        { "Chile",          "Spanish"    },
        { "China",          "Chinese"    },
        { "Colombia",       "Spanish"    },
        { "Czech Republic", "All"        },
        { "Denmark",        "Danish"     },
        { "Egypt",          "Arabic"     },
        { "Finland",        "Finnish"    },
        { "France",         "French"     },
        { "Germany",        "German"     },
        { "Greece",         "Greek"      },
        { "Hong Kong",      "Chinese"    },
        { "Hungary",        "Hungarian"  },
        { "India",          "Hindi"      }, // default Hindi; user can change
        { "Indonesia",      "Indonesian" },
        { "Ireland",        "English"    },
        { "Israel",         "Hebrew"     },
        { "Italy",          "Italian"    },
        { "Japan",          "Japanese"   },
        { "Jordan",         "Arabic"     },
        { "Kenya",          "Swahili"    },
        { "Korea",          "Korean"     },
        { "Malaysia",       "Malay"      },
        { "Mexico",         "Spanish"    },
        { "Nepal",          "Nepali"     },
        { "Netherlands",    "Dutch"      },
        { "New Zealand",    "English"    },
        { "Nigeria",        "English"    },
        { "Norway",         "Norwegian"  },
        { "Pakistan",       "Urdu"       },
        { "Philippines",    "All"        }, // multilingual: Filipino/English
        { "Poland",         "Polish"     },
        { "Portugal",       "Portuguese" },
        { "Romania",        "Romanian"   },
        { "Russia",         "Russian"    },
        { "Saudi Arabia",   "Arabic"     },
        { "Singapore",      "English"    },
        { "South Africa",   "English"    },
        { "Spain",          "Spanish"    },
        { "Sri Lanka",      "Sinhala"    },
        { "Sweden",         "Swedish"    },
        { "Switzerland",    "All"        }, // multilingual: DE/FR/IT
        { "Taiwan",         "Chinese"    },
        { "Thailand",       "Thai"       },
        { "Turkey",         "Turkish"    },
        { "Ukraine",        "Ukrainian"  },
        { "United Arab Emirates", "Arabic" },
        { "United Kingdom", "English"    },
        { "United States",  "English"    },
        { "Vietnam",        "Vietnamese" },
    };

    /// <summary>
    /// Returns the default language for a given region display name.
    /// Returns "All" if no mapping exists.
    /// </summary>
    public static string GetDefaultLanguageForRegion(string regionName)
    {
        return RegionDefaultLanguage.TryGetValue(regionName, out var lang) ? lang : "All";
    }

    // ── Genre map ─────────────────────────────────────────────────────────────

    public static readonly Dictionary<int, string> GenreMap = new()
    {
        { 28,    "Action"          },
        { 12,    "Adventure"       },
        { 16,    "Animation"       },
        { 35,    "Comedy"          },
        { 80,    "Crime"           },
        { 99,    "Documentary"     },
        { 18,    "Drama"           },
        { 10751, "Family"          },
        { 14,    "Fantasy"         },
        { 36,    "History"         },
        { 27,    "Horror"          },
        { 10402, "Music"           },
        { 9648,  "Mystery"         },
        { 10749, "Romance"         },
        { 878,   "Science Fiction" },
        { 10770, "TV Movie"        },
        { 53,    "Thriller"        },
        { 10752, "War"             },
        { 37,    "Western"         },
    };

    // ── Image helpers ─────────────────────────────────────────────────────────

    public static string GetImagePrefix(ImageType quality, string type = "poster")
        => GetImagePrefix(quality.ToString(), type);

    public static string GetImagePrefix(string quality, string type = "poster")
    {
        return quality switch
        {
            "High" => type == "poster" ? TmdbImagePosterPrefixHigh : TmdbImageBackdropPrefixHigh,
            "Low" => type == "poster" ? TmdbImagePosterPrefixLow : TmdbImageBackdropPrefixLow,
            _ => type == "poster" ? TmdbImagePosterPrefix : TmdbImageBackdropPrefix,
        };
    }

    public static string GetImageSource(string prefix, string imageId)
    {
        if (string.IsNullOrWhiteSpace(imageId))
        {
            return prefix == TmdbImageBackdropPrefix || prefix == TmdbImagePosterPrefix
                ? "noposter"
                : "nocast";
        }
        return $"{prefix}{imageId}";
    }
}