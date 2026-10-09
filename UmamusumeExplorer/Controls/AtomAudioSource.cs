using CriWareLibrary;

namespace UmamusumeExplorer.Controls
{
    internal class AtomAudioSource : AudioSource
    {
        private readonly AcbReader acbReader;
        private readonly AwbReader? embeddedAwb;
        private readonly AwbReader? streamingAwb;

        public AtomAudioSource(AcbReader acbReader, AwbReader? embeddedAwb, AwbReader? streamingAwb, string name)
        {
            this.acbReader = acbReader;
            this.embeddedAwb = embeddedAwb;
            this.streamingAwb = streamingAwb;

            Name = name;
            TrackCount = acbReader.CueIdToWaveMap.Count;
        }

        public override string Name { get; }

        public override int TrackCount { get; }

        public override void Dispose()
        {
            acbReader.Dispose();
            embeddedAwb?.Dispose();
            streamingAwb?.Dispose();
        }

        public static bool TryCreate(string name, string acbPath, string awbPath, out AtomAudioSource? audioSource)
        {
            audioSource = null;

            FileStream acbFile = File.OpenRead(acbPath);
            AcbReader acbReader = new(acbFile);

            AwbReader? embeddedAwb = null;
            AwbReader? streamingAwb = null;

            if (acbReader.HasMemoryAwb)
                embeddedAwb = acbReader.GetAwb();
            if (!string.IsNullOrEmpty(awbPath))
                streamingAwb = new(File.OpenRead(awbPath));

            if (embeddedAwb == null && streamingAwb == null)
                return false;

            audioSource = new(acbReader, embeddedAwb, streamingAwb, name);

            return true;
        }

        protected override IAudioTrack[] InitializeTracks()
        {
            AtomAudioTrack[] tracks = new AtomAudioTrack[TrackCount];

            for (int i = 0; i < TrackCount; i++)
            {
                tracks[i] = new AtomAudioTrack(acbReader, embeddedAwb, streamingAwb, i);
            }

            return tracks;
        }
    }
}