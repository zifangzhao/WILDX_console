using System;
using System.Globalization;
using System.IO;

namespace USB512_interface
{
    // V1 0x7A is a separate 512-byte packet, not NPSENS01 or an NP lane.
    // Observe it only on the existing ordered decoder worker; no extra USB
    // queries or per-packet allocations are needed during acquisition.
    internal sealed class NpV1UsbAdc : IDisposable
    {
        internal const int Rate=200000, ApHz=30000, Batch=112;
        const int Words=240, Timer=187200000, MaxSkewWords=Rate/20;
        readonly Stream output;
        uint session, produced, faultFlags, lastAnchor;
        int partial;
        bool afterNp, finished;
        internal long Samples {get;private set;}
        internal long GapErrors {get;private set;}
        internal int MinCode {get;private set;}
        internal int MaxCode {get;private set;}

        internal static NpV1UsbAdc Create(string folder)
        {
            File.WriteAllLines(Path.Combine(folder,"adc_encoding.txt"),new[]{
                "source=V1 USB ExtIO PC4 ADC1_IN13","file=adc.dat","channels=1",
                "sample_rate_hz=200000","encoding=uint16 little-endian; 14 bits left-aligned; code = word >> 2",
                "timing=ADC ordinal zero is not a verified NP sample-zero alignment; final unflushed tail unknown",
                "status=see extio_adc_* in neuropixels_capture_status.txt"
            });
            return new NpV1UsbAdc(new FileStream(Path.Combine(folder,"adc.dat"),FileMode.CreateNew,
                FileAccess.Write,FileShare.Read,65536,FileOptions.SequentialScan));
        }
        internal NpV1UsbAdc(Stream output)
        {
            this.output=output;MinCode=16384;MaxCode=-1;
        }
        internal void Bind(uint freshSession)
        {
            if(freshSession==0 || session!=0)throw new IOException("ExtIO ADC requires a fresh V1 recording session.");
            session=freshSession;
        }

        // The tagged parser has checked packet magic and supplies its count
        // of completed NP packets *before* this packet. No implicit resync.
        internal void Observe(byte[] packet,long npPackets)
        {
            if(session==0 || finished || GapErrors!=0)throw new IOException("ExtIO ADC is not accepting data.");
            if(packet[2]!=0x7A) {
                if(partial!=0)Reject("interrupted ADC quartet");
                if(packet[2]!=0x76 && packet[2]!=5)Reject("unexpected USB packet type");
                afterNp=packet[2]==0x76;
                // Native P1 carries 780 bytes/AP row = 117 bytes/ADC word.
                // A device accepting the request but omitting ADC must fail
                // early, even on an otherwise continuous neural stream.
                if(afterNp && npPackets%Batch==0 &&
                   Math.Abs(npPackets*506L-Samples*117L)>=MaxSkewWords*117L)
                    Reject("NP and ADC spans differ by at least 50 ms");
                return;
            }
            faultFlags|=BitConverter.ToUInt32(packet,20);
            if(packet[3]!=1 || BitConverter.ToUInt32(packet,4)!=session ||
               BitConverter.ToUInt32(packet,8)!=Rate || BitConverter.ToUInt32(packet,24)!=Timer)
                Reject("wrong ADC version, session, sample rate or timer");
            if(partial==0 && (!afterNp || npPackets%Batch!=0))Reject("ADC outside a completed neural batch");
            afterNp=false;
            uint first=BitConverter.ToUInt32(packet,12), anchor=BitConverter.ToUInt32(packet,16);
            uint head=BitConverter.ToUInt32(packet,28);
            if(faultFlags!=0 || first!=Samples || anchor!=npPackets || head<Samples+Words ||
               head<produced || (partial!=0 && head!=produced))
                Reject("discontinuity: ordinal="+first+", anchor="+anchor+"/"+npPackets+
                    ", DMA head="+head+", flags=0x"+faultFlags.ToString("X8"));
            int min=MinCode,max=MaxCode;
            for(int i=32;i<512;i+=2) {
                int raw=packet[i]|packet[i+1]<<8;
                if((raw&3)!=0)Reject("non-left-aligned ADC word");
                int code=raw>>2;
                if(code<min)min=code;
                if(code>max)max=code;
            }
            output.Write(packet,32,Words*2);
            Samples+=Words;partial=(partial+1)&3;produced=head;lastAnchor=anchor;
            MinCode=min;MaxCode=max;
        }
        void Reject(string reason)
        {
            GapErrors++;
            throw new IOException("V1 ExtIO ADC at sample "+Samples+": "+reason+".");
        }
        internal void Complete(long apRows)
        {
            output.Flush();
            if(output.CanSeek && output.Length!=Samples*2L)Reject("adc.dat byte count mismatch");
            if(GapErrors!=0 || Samples<4*Words)Reject("no valid complete ADC group");
            if(Math.Abs(apRows*20L-Samples*3L)>=MaxSkewWords*3L)
                Reject("saved NP and ADC spans differ by at least 50 ms");
            // Stop can leave one to three complete packets of the last group.
            // Keep exactly those samples, without discarding or padding.
            finished=true;
        }
        internal string[] Status()
        {
            return new[]{
                "extio_adc_complete="+finished,"extio_adc_file=adc.dat","extio_adc_encoding=LE16_left_aligned_14",
                "extio_adc_session="+session,"extio_adc_rate_hz="+Rate,"extio_adc_samples="+Samples,
                "extio_adc_bytes="+(Samples*2L),"extio_adc_error_flags=0x"+faultFlags.ToString("X8",CultureInfo.InvariantCulture),
                "extio_adc_validation_errors="+GapErrors,"extio_adc_stopped_partial_packets="+partial,
                "extio_adc_last_np_anchor="+lastAnchor,"extio_adc_last_dma_produced="+produced,
                "extio_adc_min_code="+(Samples==0?"unknown":MinCode.ToString(CultureInfo.InvariantCulture)),
                "extio_adc_max_code="+(Samples==0?"unknown":MaxCode.ToString(CultureInfo.InvariantCulture)),
                "extio_adc_flat="+(Samples!=0 && MinCode==MaxCode)
            };
        }
        public void Dispose(){output.Dispose();}
    }
}
