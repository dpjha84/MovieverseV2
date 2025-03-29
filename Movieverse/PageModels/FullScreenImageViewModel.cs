using CommunityToolkit.Mvvm.ComponentModel;
using Movieverse.Models;

namespace Movieverse.PageModels;

[QueryProperty("ImagePath", "ImagePath")]
public partial class FullScreenImagePageModel : ObservableObject
{
	[ObservableProperty] public string imagePath;
}

[QueryProperty("Media", "Media")]
public partial class FullScreenImagesPageModel(TmdbService tmdbService) : ObservableObject
{
	[ObservableProperty] private string _imagePath = string.Empty;
	[ObservableProperty] private int _index;
	[ObservableProperty] private Tuple<VisualMedia, string, MediaType> _media = new(new VisualMedia(), string.Empty, MediaType.Movie);

	public ObservableRangeCollection<VisualMedia> CastImages { get; } = new();

	public async Task InitAsync1()
	{
		IEnumerable<WatchableVisualMedia> images;
		if (Media.Item3 == MediaType.People)
		{
			images = await tmdbService.GetCastImages(Media.Item1.Id);
		}
		else
		{
			var movie = await tmdbService.GetMovieAsync(Media.Item1.Id);
			images = movie.Images.Posters.Select(x => new WatchableVisualMedia
			{
				Id = Media.Item1.Id,
				Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), x.FilePath)
			});
		}

		CastImages.AddRange(images);
		ImagePath = Media.Item2;
		var ind = CastImages.IndexOf(CastImages.FirstOrDefault(x => x.Image == Media.Item2) ?? new VisualMedia());
		Index = ind >= 0 ? ind : 0;
	}
}
