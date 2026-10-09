using CriWareLibrary;
using NAudio.Wave;
using UmamusumeAudio;

namespace UmamusumeExplorer.Controls
{
    internal class AtomAudioTrack : IAudioTrack
    {
        private readonly AcbReader acbReader;
        private readonly AwbReader? embeddedAwb;
        private readonly AwbReader? streamingAwb;
        private readonly int cueIndex;
        private readonly uint cueId;
        private readonly Waveform waveform;

        public AtomAudioTrack(AcbReader acbReader, AwbReader? embeddedAwb, AwbReader? streamingAwb, int index)
        {
            this.acbReader = acbReader;
            this.embeddedAwb = embeddedAwb;
            this.streamingAwb = streamingAwb;
            this.cueIndex = index;

            cueId = acbReader.CueIdToWaveMap.ElementAt(index).Item1;
            waveform = acbReader.CueIdToWaveMap.ElementAt(index).Item2;
        }

        public string Name => acbReader.GetCueNameFromCueId(cueId);

        public WaveStream WaveStream
        {
            get
            {
                AwbReader? awb;
                if (waveform.Streaming == 0)
                    awb = embeddedAwb;
                else
                    awb = streamingAwb;

                if (awb == null)
                    throw new NullReferenceException("No embedded nor streaming AWB.");

                return new UmaWaveStream(awb, waveform.Id);
            }
        }
    }
}
