using System;
using System.IO;
using System.Globalization;
using System.Speech.AudioFormat;
using System.Speech.Recognition;

// One short PCM clip from an already-open dictation. No device, network or file access.
static class TalkProbe {
    internal static int Run() {
        try {
            byte[] data = new byte[16000*2*5+1]; int used=0;
            using(var input=Console.OpenStandardInput()) {
                while(used<data.Length){int n=input.Read(data,used,data.Length-used);if(n==0)break;used+=n;}
            }
            if(used<6400 || used>=data.Length || used%2!=0)return 1;
            byte[] padded=new byte[used+40000];Array.Copy(data,0,padded,6400,used);
            using(var audio=new MemoryStream(padded,false))
            using(var engine=new SpeechRecognitionEngine(new CultureInfo("en-US"))) {
                var grammar=new GrammarBuilder();grammar.Culture=engine.RecognizerInfo.Culture;
                grammar.Append(new Choices("let's talk", "next stop", "let us walk", "let's walk", "next talk"));
                engine.LoadGrammar(new Grammar(grammar));
                // Reject additional speech after the recognized phrase below.
                engine.EndSilenceTimeout=TimeSpan.FromMilliseconds(450);
                engine.EndSilenceTimeoutAmbiguous=TimeSpan.FromMilliseconds(600);
                engine.SetInputToAudioStream(audio,new SpeechAudioFormatInfo(16000,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
                var result=engine.Recognize(TimeSpan.FromSeconds(3));
                if(result==null || result.Confidence<0.72f || result.Words.Count!=2)return 1;
                if(!String.Equals(result.Text.Replace("'", ""),"lets talk",StringComparison.OrdinalIgnoreCase))return 1;
                int end=(int)((result.Audio.AudioPosition+result.Audio.Duration).TotalSeconds*16000);
                for(int i=(end+2400)*2;i<used+6400;i+=2)if(Math.Abs((int)BitConverter.ToInt16(padded,i))>1500)return 1;
                return 10;
            }
        }catch(Exception){return 2;}
    }
}
