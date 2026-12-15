using System;
using System.IO;
using System.Text;
using USB512_interface;

namespace CE32_console {
    // V1 format 6 only. NAD1 owns the otherwise unused NSG1 span. It is neither
    // the legacy misc stream nor an NP1 calibration file or media microphone.
    internal sealed class NpV1SdAdc {
        const uint Rate=200000, FaultMask=0x3fffffff, Allowed=0x40000000, Nominal=0x80000000;
        internal const string EncodingFile="adc_encoding.txt";
        static uint U(byte[] b,int at){return BitConverter.ToUInt32(b,at);}
        static void Need(bool ok,string why){if(!ok)throw new InvalidDataException("NAD1: "+why);}
        internal static bool Declared(byte[] b){return U(b,8)==6 && U(b,484)==0x3144414e;}
        static void Declaration(byte[] b){
            Need(Declared(b)&&U(b,488)==Rate&&U(b,104)==0&&U(b,108)==0&&U(b,124)==0,
                 "wrong rate or conflicting IMU grid");
            Need((U(b,504)&~FaultMask)!=Nominal,"nominal NP1 setup without permission");
        }
        internal static void Validate(byte[] h,byte[] f){
            if(!Declared(h)&&!Declared(f))return;
            Declaration(h);Declaration(f);
            Need(U(h,12)!=0&&U(h,16)==1&&U(h,20)==1&&U(h,24)==30000,"expected P1 at 30 kHz");
            Need(BitConverter.ToUInt64(h,492)==0&&U(h,500)==0&&U(f,500)==0,"invalid session endpoints");
            // The initial header predates actual probe programming.
            Need(((U(h,504)^U(f,504))&Allowed)==0,"nominal permission changed");
        }
        internal static string Label(byte[] h,byte[] f){
            if(!Declared(h))return null;
            return "ExtIO ADC 200 kS/s"+((U(f,504)&Nominal)!=0?" | NP1 nominal (uncalibrated)":"")+
                   ((U(f,504)&FaultMask)!=0?" | ADC fault — prefix only":"");
        }

        // The exporter's existing checkpoint also restores the FileStream length.
        internal struct Cursor {
            internal ulong Samples;
            internal uint Faults;
            internal bool? NominalUsed;
        }
        internal Cursor State;
        readonly Stream file;
        readonly byte[] footer;
        readonly uint permission;
        internal NpV1SdAdc(byte[] h,byte[] f,Stream destination){
            file=destination;footer=f;permission=U(h,504)&Allowed;
            State.Faults=U(h,504)&FaultMask;
        }
        // Called only after sector CRC, session, FS2 binding and NP sequence checks.
        internal int Feed(byte[] d,byte[] raw){
            Declaration(d);
            uint count=U(d,500),flags=U(d,504),faults=flags&FaultMask;
            bool nominal=(flags&Nominal)!=0;
            Need((flags&Allowed)==permission&&(!State.NominalUsed.HasValue||State.NominalUsed.Value==nominal),
                 "NP1 calibration marker changed");
            Need(BitConverter.ToUInt64(d,492)==State.Samples,"non-contiguous ADC sample ordinal");
            Need(count<=(NpImuGridCarrier.SdEnd-NpImuGridCarrier.SdOffset)/2,"payload exceeds chunk");
            Need((faults&State.Faults)==State.Faults&&(faults==0||count==0),"fault cleared or samples after a gap");
            int bytes=(int)count*2;
            NpImuGridCarrier.SdPadding(raw,bytes);
            for(int i=0;i<bytes;i+=2)Need((raw[NpImuGridCarrier.SdOffset+i]&3)==0,"invalid 14-bit alignment");
            file.Write(raw,NpImuGridCarrier.SdOffset,bytes);
            State.Samples+=count;State.Faults=faults;State.NominalUsed=nominal;
            return bytes;
        }
        internal bool Committed {
            get {return State.Samples!=0&&U(footer,60)==3&&U(footer,64)==0&&U(footer,68)>0&&
                        State.Faults==0&&(U(footer,504)&FaultMask)==0&&
                        State.NominalUsed==((U(footer,504)&Nominal)!=0)&&
                        State.Samples==BitConverter.ToUInt64(footer,492);}
        }
        internal void Describe(string folder,StringBuilder report,NpRecordingSettings settings,bool complete){
            bool ok=complete&&Committed;
            uint finalFaults=U(footer,504)&FaultMask;
            ulong staged=BitConverter.ToUInt64(footer,492);
            var text=new StringBuilder();
            text.AppendLine("extio_adc_schema=NAD1").AppendLine("extio_adc_file=adc.dat")
                .AppendLine("extio_adc_source=PC4 / ADC1_IN13").AppendLine("extio_adc_rate_hz="+Rate)
                .AppendLine("extio_adc_format=headerless uint16 little-endian; raw 14-bit code = word >> 2")
                .AppendLine("extio_adc_samples="+State.Samples).AppendLine("extio_adc_complete="+ok)
                .AppendLine("extio_adc_faults="+State.Faults).AppendLine("extio_adc_footer_faults="+finalFaults)
                .AppendLine("extio_adc_fault_bits=1 DMA; 2 ring lap; 4 stalled; 8 not armed; 16 queued tail")
                .AppendLine("extio_adc_footer_staged_samples="+staged)
                .AppendLine("np1_nominal_permitted="+(permission!=0))
                .AppendLine("np1_uncalibrated="+(State.NominalUsed.HasValue?State.NominalUsed.Value.ToString():"unknown"))
                .AppendLine("extio_adc_scope=contiguous saved prefix from ordinal zero; no synthetic tail or gap fill; metadata CRC only")
                .AppendLine("extio_adc_timing=first sample alignment to AP row zero and stop-edge coverage unknown");
            if(!ok)text.AppendLine("warning=ExtIO ADC incomplete or unverified. Only the saved prefix is available.");
            report.Append(text);
            File.WriteAllText(Path.Combine(folder,EncodingFile),text.ToString());
            settings.Context("extio_adc_output",NpRecordingSettings.Fields("file","adc.dat","sample_rate_hz",Rate,
                "sample_format","uint16_le","right_shift",2,"samples",State.Samples,"complete",ok,
                "faults",State.Faults,"footer_faults",finalFaults,"footer_staged_samples",staged,"encoding_file",EncodingFile));
            settings.Context("np1_nominal_permitted",permission!=0);
            settings.Context("np1_uncalibrated",State.NominalUsed);
        }
    }
}
