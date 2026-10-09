using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UmamusumeExplorer.Audio
{
    internal static class AudioUtility
    {
        public static long BytesToSamples(long bytes, WaveFormat waveFormat)
        {
            long convert = bytes / waveFormat.Channels / (waveFormat.BitsPerSample / 8);
            if (convert % 2 != 0)
                convert += 1;
            return convert;
        }

        public static long SamplesToBytes(long samples, WaveFormat waveFormat)
        {
            return samples * waveFormat.Channels * (waveFormat.BitsPerSample / 8);
        }
    }
}
