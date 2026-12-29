using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Search;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;

namespace ZunePlayer
{
    public sealed class LocalTrack
    {
        public StorageFile File { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Album { get; set; }
        public string Genre { get; set; }
        public TimeSpan Duration { get; set; }
        public BitmapImage Thumbnail { get; set; }

        public string Subtitle => string.IsNullOrWhiteSpace(Album) ? Artist : $"{Artist}  •  {Album}";
        public string DurationText => Duration.TotalHours >= 1
            ? Duration.ToString(@"h\:mm\:ss")
            : Duration.ToString(@"m\:ss");
    }

    public sealed partial class MainPage : Page
    {
        private readonly MediaPlayer _player = new MediaPlayer();
        private readonly DispatcherTimer _progressTimer = new DispatcherTimer();
        private readonly List<LocalTrack> _allTracks = new List<LocalTrack>();
        private readonly ObservableCollection<LocalTrack> _visibleTracks = new ObservableCollection<LocalTrack>();
        private readonly ObservableCollection<LocalTrack> _historyTracks = new ObservableCollection<LocalTrack>();

        private int _currentIndex = -1;
        private bool _updatingSlider;
        private bool _isPlaying;

        public MainPage()
        {
            InitializeComponent();
            TracksListView.ItemsSource = _visibleTracks;
            HistoryListView.ItemsSource = _historyTracks;

            _progressTimer.Interval = TimeSpan.FromMilliseconds(500);
            _progressTimer.Tick += OnProgressTick;

            _player.MediaEnded += async (s, e) =>
            {
                await Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Normal, PlayNext);
            };

            Loaded += async (s, e) => await LoadOfflineLibraryAsync();
        }

        private async Task LoadOfflineLibraryAsync()
        {
            _allTracks.Clear();
            _visibleTracks.Clear();

            var queryOptions = new QueryOptions(CommonFileQuery.OrderByTitle, new[]
            {
                ".mp3", ".flac", ".m4a", ".aac", ".wav", ".wma", ".ogg"
            });
            queryOptions.FolderDepth = FolderDepth.Deep;

            var query = KnownFolders.MusicLibrary.CreateFileQueryWithOptions(queryOptions);
            var files = await query.GetFilesAsync();

            foreach (var file in files)
            {
                var props = await file.Properties.GetMusicPropertiesAsync();
                var track = new LocalTrack
                {
                    File = file,
                    Title = string.IsNullOrWhiteSpace(props.Title) ? file.DisplayName : props.Title,
                    Artist = string.IsNullOrWhiteSpace(props.Artist) ? "Unknown Artist" : props.Artist,
                    Album = props.Album ?? string.Empty,
                    Genre = props.Genre.FirstOrDefault() ?? "Unknown Genre",
                    Duration = props.Duration
                };
                _allTracks.Add(track);
                _visibleTracks.Add(track);
            }
        }

        private void OnCategoryTapped(object sender, TappedRoutedEventArgs e)
        {
            if (!(sender is TextBlock tapped)) return;
            var mode = tapped.Tag as string ?? "songs";

            var accent = (Brush)Application.Current.Resources["ZuneAccentBrush"];
            var muted = (Brush)Application.Current.Resources["ZuneTextSecondaryBrush"];

            foreach (var child in CategoryList.Children.OfType<TextBlock>())
            {
                var active = (child.Tag as string) == mode;
                child.Foreground = active ? accent : muted;
                child.FontWeight = active ? Windows.UI.Text.FontWeights.SemiBold : Windows.UI.Text.FontWeights.Light;
            }

            IEnumerable<LocalTrack> sorted;
            switch (mode)
            {
                case "albums":
                    sorted = _allTracks.OrderBy(t => t.Album).ThenBy(t => t.Title);
                    break;
                case "artists":
                    sorted = _allTracks.OrderBy(t => t.Artist).ThenBy(t => t.Title);
                    break;
                case "genres":
                    sorted = _allTracks.OrderBy(t => t.Genre).ThenBy(t => t.Title);
                    break;
                default:
                    sorted = _allTracks.OrderBy(t => t.Title);
                    break;
            }

            _visibleTracks.Clear();
            foreach (var t in sorted) _visibleTracks.Add(t);
        }

        private async void OnTrackItemClick(object sender, ItemClickEventArgs e)
        {
            if (e.ClickedItem is LocalTrack track)
            {
                _currentIndex = _visibleTracks.IndexOf(track);
                await PlayTrackAsync(track);
                MainPivot.SelectedIndex = 2; // Jump to now playing pivot
            }
        }

        private async Task PlayTrackAsync(LocalTrack track)
        {
            var source = MediaSource.CreateFromStorageFile(track.File);
            _player.Source = source;
            _player.Play();
            _isPlaying = true;
            _progressTimer.Start();

            NowPlayingTitle.Text = track.Title.ToLowerInvariant();
            NowPlayingArtist.Text = track.Subtitle.ToLowerInvariant();
            MiniTitle.Text = track.Title.ToLowerInvariant();
            MiniSubtitle.Text = track.Artist.ToLowerInvariant();
            PlayPauseButton.Content = "\uE769"; // Pause

            _historyTracks.Remove(track);
            _historyTracks.Insert(0, track);

            try
            {
                var thumb = await track.File.GetThumbnailAsync(ThumbnailMode.MusicView, 320);
                if (thumb != null)
                {
                    var bmp = new BitmapImage();
                    await bmp.SetSourceAsync(thumb);
                    NowPlayingArt.Source = bmp;
                    track.Thumbnail = bmp;
                }
            }
            catch
            {
                NowPlayingArt.Source = null;
            }
        }

        private void OnPlayPauseClick(object sender, RoutedEventArgs e)
        {
            if (_currentIndex < 0 && _visibleTracks.Count > 0)
            {
                _currentIndex = 0;
                _ = PlayTrackAsync(_visibleTracks[0]);
                return;
            }

            if (_isPlaying)
            {
                _player.Pause();
                _isPlaying = false;
                PlayPauseButton.Content = "\uE768"; // Play
                _progressTimer.Stop();
            }
            else
            {
                _player.Play();
                _isPlaying = true;
                PlayPauseButton.Content = "\uE769"; // Pause
                _progressTimer.Start();
            }
        }

        private async void PlayNext()
        {
            if (_visibleTracks.Count == 0) return;
            _currentIndex = (_currentIndex + 1) % _visibleTracks.Count;
            await PlayTrackAsync(_visibleTracks[_currentIndex]);
        }

        private void OnNextClick(object sender, RoutedEventArgs e) => PlayNext();

        private async void OnPrevClick(object sender, RoutedEventArgs e)
        {
            if (_visibleTracks.Count == 0) return;
            _currentIndex = (_currentIndex - 1 + _visibleTracks.Count) % _visibleTracks.Count;
            await PlayTrackAsync(_visibleTracks[_currentIndex]);
        }

        private void OnProgressTick(object sender, object e)
        {
            var session = _player.PlaybackSession;
            if (session.NaturalDuration.TotalSeconds <= 0) return;

            _updatingSlider = true;
            SeekSlider.Value = (session.Position.TotalSeconds / session.NaturalDuration.TotalSeconds) * 100.0;
            ElapsedText.Text = session.Position.ToString(@"m\:ss");
            RemainingText.Text = session.NaturalDuration.ToString(@"m\:ss");
            _updatingSlider = false;
        }

        private void OnSeekValueChanged(object sender, Windows.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (_updatingSlider) return;
            var session = _player.PlaybackSession;
            if (session.NaturalDuration.TotalSeconds <= 0) return;

            var target = TimeSpan.FromSeconds((e.NewValue / 100.0) * session.NaturalDuration.TotalSeconds);
            session.Position = target;
        }

        private void OnMiniBarTapped(object sender, TappedRoutedEventArgs e)
        {
            MainPivot.SelectedIndex = 2;
        }
    }
}
