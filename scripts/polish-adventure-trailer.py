#!/usr/bin/env python3
"""Remaster the ORIGINAL menu trailer from an explicitly provided prior release.

No changes to the user-provided portrait prologue. Work shot-by-shot to keep
interpolation from bridging actual hard cuts. Preserve the narration timing and
all nine original scenes. This is post-production, not a geometry re-render.
"""
import argparse
import json
import re
import subprocess as sp
from pathlib import Path
from tempfile import TemporaryDirectory

ORIGINAL_HASH = '95f958e26739ba8d9981c9129a4c0b3cf78032e780ef4c08abef7d5a52fdb5ba'
# Source frames at hard cuts (20fps), verified using scene-detection and frames.
CUTS = [0, 72, 145, 235, 292, 345, 417, 488, 578, 688]
# Preserve the warmer kitchen/garage colours; separately recover outside shadow detail.
GAMMA = [1.18, 1.27, 1.17, 1.11, 1.24, 1.40, 1.05, 1.19, 1.19]
SAT = [1.04, 1.05, 1.03, .96, 1.02, 1.07, .96, 1.03, 1.03]

def ffmpeg(*args):
    sp.run(['ffmpeg','-hide_banner','-loglevel','error','-y',*map(str,args)],check=True)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    from hashlib import sha256
    assert sha256(args.source.read_bytes()).hexdigest() == ORIGINAL_HASH, "Use the exact original trailer, not an already re-encoded file"
    with TemporaryDirectory(prefix='lobo-trailer-') as name:
        temp = Path(name)
        segments = []
        for i,(start,end) in enumerate(zip(CUTS,CUTS[1:])):
            segment = temp / f'{i:02}.mp4'
            # Round the cumulative boundary, not each duration independently.
            out_count = (end*3+1)//2 - (start*3+1)//2
            # tpad supplies the terminal frame so mci does not drop a shot tail.
            vf = f'trim=start_frame={start}:end_frame={end},setpts=PTS-STARTPTS,'
            vf += 'tpad=stop_mode=clone:stop_duration=0.15,'
            vf += 'minterpolate=fps=30:mi_mode=mci:mc_mode=aobmc:me_mode=bidir:vsbmc=1:scd=fdiff:scd_threshold=6,tpad=stop_mode=clone:stop_duration=0.25,'
            vf += f'eq=gamma={GAMMA[i]}:contrast=1.04:saturation={SAT[i]},'
            vf += 'unsharp=5:5:0.35:3:3:0,scale=in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p'
            ffmpeg('-threads','2','-i',args.source,'-an','-filter_threads','2','-vf',vf,'-frames:v',out_count,
                   '-c:v','libx264','-preset','medium','-crf','19','-maxrate','2400k','-bufsize','3600k',
                   '-threads','2','-profile:v','high','-level:v','4.0','-color_range','tv',
                   '-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709',
                   '-g','60','-keyint_min','30','-sc_threshold','0',segment)
            frames = sp.check_output(['ffprobe','-v','error','-select_streams','v:0','-show_entries','stream=nb_frames','-of','csv=p=0',str(segment)],text=True)
            assert int(frames.strip().split(",")[0]) == out_count, (i, int(frames.strip().split(",")[0]), out_count)
            print(f"Shot {i+1}: {out_count} frames", flush=True)
            segments.append(segment)
        playlist = temp / 'list.txt'
        playlist.write_text(''.join(f"file '{p.name}'\n" for p in segments))
        # Two-pass loudness analysis, preserve exact original narration.
        report = sp.run(['ffmpeg','-hide_banner','-i',str(args.source),'-af',
                         'loudnorm=I=-19:TP=-1.5:LRA=6:print_format=json',
                         '-vn','-f','null','-'],capture_output=True,text=True,check=True)
        measured = json.loads(re.search(r'\{\s*"input_i".*?\}', report.stderr, re.S).group())
        loudnorm = 'loudnorm=I=-19:TP=-1.5:LRA=6:' + ':'.join(
            f'measured_{kind}={measured["input_"+kind]}' for kind in ('i','tp','lra','thresh'))
        loudnorm += f':offset={measured["target_offset"]}:linear=true:print_format=summary'
        master = temp / "master.mp4"
        ffmpeg('-f','concat','-safe','1','-i',playlist,'-i',args.source,
               '-map','0:v:0','-map','1:a:0','-c:v','copy','-af',loudnorm,
               '-c:a','aac','-b:a','128k','-ar','48000',
               '-movflags','+faststart','-t','34.4',master)
        # Re-clock decoded frame indices after concat, so segment edit-list
        # rounding never accumulates an audio/shot drift. Pad the final still
        # if the master muxer elided tail packets. Browser-friendly size.
        ffmpeg('-i',master,'-vf','setpts=N/(30*TB),fps=30,tpad=stop_mode=clone:stop_duration=0.25',
               '-frames:v','1032','-c:v','libx264','-preset','slow','-crf','22','-maxrate','1500k',
               '-bufsize','2700k','-threads','3','-color_range','tv','-colorspace','bt709',
               '-color_primaries','bt709','-color_trc','bt709','-g','60','-c:a','copy',
               '-movflags','+faststart','-t','34.4',args.output)
if __name__ == '__main__':
    main()
