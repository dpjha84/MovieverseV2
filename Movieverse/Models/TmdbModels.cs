namespace Movieverse.Models;

public class MovieResult
{
    public bool adult { get; set; }
    public List<int> genre_ids { get; set; }
    public int id { get; set; }
    public string original_language { get; set; }
    public double popularity { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
    public string backdrop_path { get; set; }
    public string original_title { get; set; }
    public string original_name { get; set; }
    public string overview { get; set; }
    public string poster_path { get; set; }
    public string profile_path { get; set; }
    public string release_date { get; set; }
    public string title { get; set; }
    public string name { get; set; }
    public bool video { get; set; }

    public string ThumbnailPath => poster_path ?? backdrop_path;
}

public class PersonResult
{
    public bool adult { get; set; }
    public List<string> also_known_as { get; set; }
    public string biography { get; set; }
    public string birthday { get; set; }
    public object deathday { get; set; }
    public int gender { get; set; }
    public object homepage { get; set; }
    public int id { get; set; }
    public string imdb_id { get; set; }
    public string known_for_department { get; set; }
    public string name { get; set; }
    public string place_of_birth { get; set; }
    public double popularity { get; set; }
    public string profile_path { get; set; }
    public TvCreditsResult tv_credits { get; set; }

    public string ProfilePath => Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Profile), profile_path);
}

public class Cast
{
    public bool adult { get; set; }
    public int gender { get; set; }
    public int id { get; set; }
    public string known_for_department { get; set; }
    public string name { get; set; }
    public string original_name { get; set; }
    public double popularity { get; set; }
    public string profile_path { get; set; }
    public int cast_id { get; set; }
    public string character { get; set; }
    public string credit_id { get; set; }
    public int order { get; set; }
}

public class Crew
{
    public bool adult { get; set; }
    public int gender { get; set; }
    public int id { get; set; }
    public string known_for_department { get; set; }
    public string name { get; set; }
    public string original_name { get; set; }
    public double popularity { get; set; }
    public string profile_path { get; set; }
    public string credit_id { get; set; }
    public string department { get; set; }
    public string job { get; set; }
}

public class TvCast
{
    public bool adult { get; set; }
    public string backdrop_path { get; set; }
    public List<int> genre_ids { get; set; }
    public int id { get; set; }
    public List<string> origin_country { get; set; }
    public string original_language { get; set; }
    public string original_name { get; set; }
    public string overview { get; set; }
    public double popularity { get; set; }
    public string poster_path { get; set; }
    public string first_air_date { get; set; }
    public string name { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
    public string character { get; set; }
    public string credit_id { get; set; }
    public int episode_count { get; set; }
}

public class TvCrew
{
    public bool adult { get; set; }
    public string backdrop_path { get; set; }
    public List<int> genre_ids { get; set; }
    public int id { get; set; }
    public List<string> origin_country { get; set; }
    public string original_language { get; set; }
    public string original_name { get; set; }
    public string overview { get; set; }
    public double popularity { get; set; }
    public string poster_path { get; set; }
    public string first_air_date { get; set; }
    public string name { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
    public string credit_id { get; set; }
    public string department { get; set; }
    public int episode_count { get; set; }
    public string job { get; set; }
}

public class TvCreditsResult
{
    public int id { get; set; }
    public List<TvCast> cast { get; set; }
    public List<TvCrew> crew { get; set; }
}

public class CreditsResult
{
    public int id { get; set; }
    public List<Cast> cast { get; set; }
    public List<Crew> crew { get; set; }
}

public class AuthorDetails
{
    public string name { get; set; }
    public string username { get; set; }
    public string avatar_path { get; set; }
    public double? rating { get; set; }
}

public class ReviewResult : IdentifiableMedia
{
    public string author { get; set; }
    public AuthorDetails author_details { get; set; }
    public string content { get; set; }
    public DateTime created_at { get; set; }
    public string id { get; set; }
    public DateTime updated_at { get; set; }
    public string url { get; set; }
}

public class PersonAsCast
{
    public bool adult { get; set; }
    public string backdrop_path { get; set; }
    public List<int> genre_ids { get; set; }
    public int id { get; set; }
    public string original_language { get; set; }
    public string original_title { get; set; }
    public string overview { get; set; }
    public double popularity { get; set; }
    public string poster_path { get; set; }
    public string release_date { get; set; }
    public string title { get; set; }
    public bool video { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
    public string character { get; set; }
    public string credit_id { get; set; }
    public int order { get; set; }
}

public class PersonAsCrew
{
    public bool adult { get; set; }
    public string backdrop_path { get; set; }
    public List<int> genre_ids { get; set; }
    public int id { get; set; }
    public string original_language { get; set; }
    public string original_title { get; set; }
    public string overview { get; set; }
    public double popularity { get; set; }
    public string poster_path { get; set; }
    public string release_date { get; set; }
    public string title { get; set; }
    public bool video { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
    public string credit_id { get; set; }
    public string department { get; set; }
    public string job { get; set; }
}

public class CastMoviesResult
{
    public List<PersonAsCast> cast { get; set; }
    public List<PersonAsCrew> crew { get; set; }
    public int id { get; set; }
}

public class Media : IMedia
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string OriginalLanguage { get; set; }
    public string Backdrop { get; set; }
    public string ReleaseYear { get; set; }
    public List<Genre> Genres { get; set; }
    public string DisplayTitle { get; set; }
    public MediaType MediaType { get; set; }
    public string BirthDay { get; set; }
    public string PlaceOfBirth { get; set; }
    public string Bio { get; set; }
    public string Tagline { get; set; }
    public string Budget { get; set; }
    public string Runtime { get; set; }
    public string Revenue { get; set; }
    public string Character { get; set; }
    public string ImdbId { get; set; }
    public List<Season> Seasons { get; set; }
    public string Overview { get; set; }
    public string ReleaseDate { get; set; }
    public string TmdbRating { get; set; }
    public string Image { get; set; }
    public string GenreText { get; set; }
}

public class PersonImageResult
{
    public int id { get; set; }
    //public List<Profile> profiles { get; set; }
}

//public class Profile
//{
//    public double aspect_ratio { get; set; }
//    public int height { get; set; }
//    public object iso_639_1 { get; set; }
//    public string file_path { get; set; }
//    public double vote_average { get; set; }
//    public int vote_count { get; set; }
//    public int width { get; set; }
//}

public class KnownFor
{
    public bool adult { get; set; }
    public string backdrop_path { get; set; }
    public int id { get; set; }
    public string name { get; set; }
    public string original_language { get; set; }
    public string original_name { get; set; }
    public string overview { get; set; }
    public string poster_path { get; set; }
    public string media_type { get; set; }
    public List<int> genre_ids { get; set; }
    public double popularity { get; set; }
    public string first_air_date { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
    public List<string> origin_country { get; set; }
    public string title { get; set; }
    public string original_title { get; set; }
    public string release_date { get; set; }
    public bool? video { get; set; }
}

public class MovieDetailResult : MovieResult
{
    public object belongs_to_collection { get; set; }
    public double budget { get; set; }
    public List<Genre> genres { get; set; }
    public string homepage { get; set; }
    public string imdb_id { get; set; }
    public string original_language { get; set; }
    public double popularity { get; set; }
    public List<ProductionCompany> production_companies { get; set; }
    public List<ProductionCountry> production_countries { get; set; }
    public double revenue { get; set; }
    public int runtime { get; set; }
    public List<SpokenLanguage> spoken_languages { get; set; }
    public string status { get; set; }
    public string tagline { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
}

public class Genre
{
    public int id { get; set; }
    public string name { get; set; }
}

public class CreatedBy
{
    public int id { get; set; }
    public string credit_id { get; set; }
    public string name { get; set; }
    public int gender { get; set; }
    public object profile_path { get; set; }
}

public class LastEpisodeToAir
{
    public int id { get; set; }
    public string name { get; set; }
    public string overview { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
    public string air_date { get; set; }
    public int episode_number { get; set; }
    public string production_code { get; set; }
    public int? runtime { get; set; } = 150;
    public int season_number { get; set; }
    public int show_id { get; set; }
    public string still_path { get; set; }
}

public class Network
{
    public int id { get; set; }
    public string logo_path { get; set; }
    public string name { get; set; }
    public string origin_country { get; set; }
}

public class ProductionCompany
{
    public int id { get; set; }
    public string logo_path { get; set; }
    public string name { get; set; }
    public string origin_country { get; set; }
}

public class ProductionCountry
{
    public string iso_3166_1 { get; set; }
    public string name { get; set; }
}

public class SeriesDetailResult
{
    public bool adult { get; set; }
    public string backdrop_path { get; set; }
    public List<CreatedBy> created_by { get; set; }
    public List<int> episode_run_time { get; set; }
    public string first_air_date { get; set; }
    public List<Genre> genres { get; set; }
    public string homepage { get; set; }
    public int id { get; set; }
    public bool in_production { get; set; }
    public List<string> languages { get; set; }
    public string last_air_date { get; set; }
    public LastEpisodeToAir last_episode_to_air { get; set; }
    public string name { get; set; }
    public object next_episode_to_air { get; set; }
    public List<Network> networks { get; set; }
    public int number_of_episodes { get; set; }
    public int number_of_seasons { get; set; }
    public List<string> origin_country { get; set; }
    public string original_language { get; set; }
    public string original_name { get; set; }
    public string overview { get; set; }
    public double popularity { get; set; }
    public string poster_path { get; set; }
    public List<ProductionCompany> production_companies { get; set; }
    public List<ProductionCountry> production_countries { get; set; }
    public List<Season> seasons { get; set; }
    public List<SpokenLanguage> spoken_languages { get; set; }
    public string status { get; set; }
    public string tagline { get; set; }
    public string type { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
}

public class SeriesResult
{
    public string backdrop_path { get; set; }
    public string first_air_date { get; set; }
    public List<int> genre_ids { get; set; }
    public int id { get; set; }
    public string name { get; set; }
    public List<string> origin_country { get; set; }
    public string original_language { get; set; }
    public string original_name { get; set; }
    public string overview { get; set; }
    public double popularity { get; set; }
    public string poster_path { get; set; }
    public double vote_average { get; set; }
    public int vote_count { get; set; }
}

public class Season : IMedia
{
    public string air_date { get; set; }
    public int episode_count { get; set; }
    public int id { get; set; }
    public string name { get; set; }
    public string overview { get; set; }
    public string poster_path { get; set; }
    public int season_number { get; set; }
    public double vote_average { get; set; }
    public string Image => Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), poster_path);
}

public class SpokenLanguage
{
    public string english_name { get; set; }
    public string iso_639_1 { get; set; }
    public string name { get; set; }
}