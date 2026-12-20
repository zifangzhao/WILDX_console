using System;
using System.IO;
using System.Text;
using USB512_interface;

namespace CE32_console {
    // Export half of the NAD1 layout declared with NpSdGeometry.
    internal sealed partial class NpV1SdAdc {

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
