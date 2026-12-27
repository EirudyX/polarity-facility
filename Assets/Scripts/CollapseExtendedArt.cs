using UnityEngine;
using static PolarityFacility.CollapseCourse;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private const float ChunkLength = 34f;
        private const float DetailRange = 47f;
        private const float UnloadRange = 103f;
        private TrackChunk[] trackChunks;
        private readonly int[] wingByCam = { -1, -1 };
        private readonly Light[] routeLamps = new Light[2];
        private int chunkBuildCount;
        private double chunkBuildPeak;
        private static readonly Color DeckCeramic = new Color32(139, 158, 167, 255);

        private sealed class TrackChunk
        {
            internal Transform Root, Backdrop;
            internal Transform BypassLight, BypassTrack;
            internal Renderer[] ContactLamps;
            internal (RamGate Data, Transform Head, Renderer Lamp, Transform Extended, Transform Clear)[] Rams;
        }

        private void UpdateExtendedRoute()
        {
            if (trackChunks == null)
                trackChunks = new TrackChunk[Mathf.CeilToInt((FinalApproach + 13f - ExtensionStart) / ChunkLength)];
            float a = PlayerFocus(0).x, b = PlayerFocus(1).x;
            for (int i = 0; i < trackChunks.Length; i++)
            {
                float start = ExtensionStart + i * ChunkLength;
                float end = Mathf.Min(start + ChunkLength, FinalApproach + 13f);
                float distance = Mathf.Min(RangeDistance(a, start, end), RangeDistance(b, start, end));
                TrackChunk chunk = trackChunks[i];
                if (chunk == null && distance < DetailRange)
                {
                    long before = System.Diagnostics.Stopwatch.GetTimestamp();
                    chunk = trackChunks[i] = BuildTrackChunk(i, start, end);
                    double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - before) * 1000d /
                        System.Diagnostics.Stopwatch.Frequency;
                    chunkBuildCount++;
                    chunkBuildPeak = System.Math.Max(chunkBuildPeak, ms);
                }
                if (chunk == null) continue;
                if (distance > UnloadRange)
                {
                    chunk.Root.gameObject.SetActive(false);
                    chunk.Backdrop.gameObject.SetActive(false);
                    Destroy(chunk.Root.gameObject);
                    Destroy(chunk.Backdrop.gameObject);
                    trackChunks[i] = null;
                    continue;
                }
                bool visible = distance < DetailRange + 5;
                if (chunk.Root.gameObject.activeSelf != visible)
                {
                    chunk.Root.gameObject.SetActive(visible);
                    chunk.Backdrop.gameObject.SetActive(visible);
                }
                if (!visible) continue;
                if (chunk.BypassLight != null) chunk.BypassLight.gameObject.SetActive(!course.BypassOpen);
                if (chunk.BypassTrack != null) chunk.BypassTrack.gameObject.SetActive(course.BypassOpen);
                if (chunk.ContactLamps != null)
                    for (int lane = 0; lane < chunk.ContactLamps.Length; lane++)
                        chunk.ContactLamps[lane].sharedMaterial = Tone((course.BypassMask & (1 << lane)) != 0 ? Mint : Frame, Surface.Glow);
                foreach (var ram in chunk.Rams)
                {
                    float depth = ram.Data.Depth(course.Time);
                    bool blocked = PistonIsExtended(depth);
                    ram.Head.localPosition = new Vector3(ram.Data.X, ram.Data.Upper ? Ceiling - .39f : .39f, depth);
                    ram.Lamp.sharedMaterial = Tone(blocked ? Amber : Mint, Surface.Glow);
                    ram.Extended.gameObject.SetActive(blocked);
                    ram.Clear.gameObject.SetActive(!blocked);
                }
            }
            wingByCam[0] = WingAt(a);
            wingByCam[1] = WingAt(b);
            UpdateRouteLamps(a, b);
        }

        private void UpdateRouteLamps(float a, float b)
        {
            for (int lane = 0; lane < routeLamps.Length; lane++)
            {
                float x = lane == 0 ? a : b;
                if (routeLamps[lane] == null)
                    routeLamps[lane] = WorkshopSpot(platforms, new Vector3(0, 6.45f, -4.15f),
                        new Vector3(2.1f, .7f, 0), Ice, 2.0f, 15, 77);
                Light lamp = routeLamps[lane];
                lamp.enabled = x >= ExtensionStart && course.Balls[lane].InPlay;
                lamp.intensity = .38f * (lane == 0 || !course.Balls[0].InPlay ? 1 : Mathf.InverseLerp(8, 11, Mathf.Abs(a - b)));
                lamp.transform.localPosition = new Vector3(x + 3, 6.45f, -4.15f);
                lamp.color = wingByCam[lane] < 0 || Wings[wingByCam[lane]].Kind != WingKind.Service
                    ? new Color(.68f, .81f, 1) : new Color(1, .81f, .66f);
            }
        }

        private static float RangeDistance(float x, float left, float right) => Mathf.Max(left - x, x - right);

        private static int WingAt(float x)
        {
            for (int i = Wings.Length - 1; i >= 0; i--)
                if (x >= Wings[i].Start) return i;
            return -1;
        }

        private TrackChunk BuildTrackChunk(int index, float from, float to)
        {
            var chunk = new TrackChunk
            {
                Root = Child("Route deck " + (index + 1), platforms),
                Backdrop = Child("Extended shaft panorama " + (index + 1), backgroundLayers[2])
            };
            int wing = Mathf.Max(0, WingAt((from + to) * .5f));
            Wing spec = Wings[wing];
            Color steel = spec.Kind == WingKind.Service ? Oxide : spec.Kind == WingKind.Induction ? BluedSteel : Structural;
            Color reveal = spec.Kind == WingKind.Service ? Amber : spec.Kind == WingKind.Induction ? Magnetic : Ice;

            for (int i = FarRail + 1; i < Rails.Length; i++)
            {
                Rail rail = Rails[i];
                float start = Mathf.Max(rail.Start, from, OpeningDeckEnd);
                float end = Mathf.Min(rail.End, to);
                if (end - start < .035f) continue;
                BuildTrackSlice(chunk.Root, rail, start, end, steel);
            }

            foreach (BeamGate beam in ExtraBeams)
                if (beam.X >= from && beam.X < to)
                {
                    Transform signal = DrawRemoteLaser(Mount(chunk.Root,beam.X), beam);
                    if (beam.X == BypassBeam)
                    {
                        chunk.BypassLight = signal;
                        chunk.BypassTrack = Tile("Bypass safe witness", chunk.Root, beam.X, -.20f, -1.83f,
                            .54f, .076f, Mint, .04f, Surface.Glow);
                    }
                }

            if (BypassContact >= from && BypassContact < to) chunk.ContactLamps = DrawBypassTouchpoints(Mount(chunk.Root,BypassContact));

            var rams = new System.Collections.Generic.List<(RamGate, Transform, Renderer, Transform, Transform)>();
            foreach (RamGate ram in ExtraRams)
                if (ram.X >= from && ram.X < to) rams.Add(BuildRemotePiston(Mount(chunk.Root,ram.X), ram));
            chunk.Rams = rams.ToArray();

            foreach (InductionZone zone in ExtraFields)
            {
                float start = Mathf.Max(zone.Start, from), end = Mathf.Min(zone.End, to);
                if (end > start + .08f) DrawRemoteField(Mount(chunk.Root,end), zone, start, end);
            }
            foreach (JumpCue cue in RouteJumps)
            {
                int n = cue.Height > 1 ? -1 : 1;
                if (cue.Begin >= from && cue.Begin < to)
                    for (int i = 0; i < 3; i++)
                        Tile("Charge approach marks", Mount(chunk.Root,cue.Begin), cue.Begin + i * .21f, cue.Height - n * .20f, -1.748f,
                            .063f, .18f, Amber, .04f, Surface.Plate);
                if (cue.Release >= from && cue.Release < to)
                    Tile("Takeoff line", Mount(chunk.Root,cue.Release), cue.Release, cue.Height - n * .12f, -1.755f,
                        .082f, .24f, Ceramic, .055f, Surface.Glow);
            }
            for (int i = 0; i < Wings.Length; i++)
            {
                Wing room = Wings[i];
                float sliceStart = Mathf.Max(from, room.Start), sliceEnd = Mathf.Min(to, room.End);
                if (sliceEnd > sliceStart)
                {
                    Color tint = room.Kind == WingKind.Service ? Amber : room.Kind == WingKind.Induction ? Magnetic : Ice;
                    DrawMaintenanceScenery(chunk, index, sliceStart, sliceEnd, room.Kind, tint);
                }
                if (Wings[i].Start >= from && Wings[i].Start < to)
                    DrawWingEntry(Mount(chunk.Root,Wings[i].Start+2), Wings[i], i, reveal);
                float landmark = room.Start + (room.End - room.Start) * .42f;
                if (landmark >= from && landmark < to) DrawWingLandmark(chunk.Root, room, i, landmark);
            }
            return chunk;
        }

        private const float OpeningDeckEnd = 119f;

        private void BuildTrackSlice(Transform parent, Rail rail, float start, float end, Color casing)
        {
            int count=Mathf.Max(1,Mathf.RoundToInt((end-start)/2f));
            for(int i=0;i<count;i++){
                float a=Mathf.Lerp(start,end,(float)i/count), b=Mathf.Lerp(start,end,(i+1f)/count);
                var root=Child("Breakaway deck",parent);
                BuildPlate(root,rail,a,b,casing);
                plates.Add((root,b,rail.Height,-1));
            }
        }
        private void BuildPlate(Transform parent,Rail rail,float start,float end,Color casing){
            float length = end - start, mid = (start + end) * .5f;
            float y = rail.Height;
            int n = rail.Normal;
            var panel=Part(parent,"tile",new Vector3(mid,y,0),Gold);
            panel.localRotation=Quaternion.Euler(0,0,n<0?180:0);
            panel.localScale=new Vector3(length/2,1.30f,1);
            Tile("Wear edge",parent,mid,y-.045f*n,-1.65f,length-.018f,.09f,Ceramic,.04f,Surface.Glow);
            Tile("Live conductor",parent,mid,y-.17f*n,-1.66f,length*.94f,.071f,
                PoleColor(rail.Charge),.055f,Surface.Glow);
            if(rail.Charge!=0 && length>1 && (int)(mid-rail.Start)%6<2)
                Label("Pole",rail.Charge>0?"+":"-",parent,new Vector3(mid,y-.56f*n,-1.72f),.36f,Ceramic);
            foreach (float edge in new[] { rail.Start, rail.End })
            {
                if (edge < start - .01f || edge > end + .01f) continue;
                float inward = edge == rail.Start ? .21f : -.21f;
                Tile("Rail end plate", parent, edge + inward, y - .55f * n, 0, .39f, .98f, casing, 3.37f);
                Tile("Edge lip marker", parent, edge + inward, y - .04f * n, -.98f, .078f, .09f, Amber, 1.14f, Surface.Plate);
            }
        }

        private Transform DrawRemoteLaser(Transform root, BeamGate gate)
        {
            float x = gate.X, y = gate.Height;
            float railY = gate.Upper ? Ceiling : 0;
            int n = gate.Upper ? -1 : 1;
            Color energy = gate.Arc ? Magnetic : Positive;
            var signal = Child("Live beam", root);
            foreach (float z in new[] { -1.92f, 1.92f })
            {
                Tile("Anchored beam pedestal", root, x, (railY + y) / 2f, z,
                    .18f, Mathf.Abs(y - railY) + .12f, BluedSteel, .27f);
                Tile("Lens housing", root, x, y, z, .43f, .32f, Structural, .37f);
            }
            if(gate.Height==1.07f)
                for(int j=0;j<8;j++) Tile("High grid",signal,x,1.25f+j*.41f,0,.08f,.42f,Positive,.12f,Surface.Glow);
            Tile("Beam through ball lane", signal, x, y, 0, 2 * LaserHalfWidth, 2 * LaserHalfHeight, energy, 3.86f, Surface.Glow);
            Tile("Beam core", signal, x, y, 0, .029f, .031f, new Color(1, .71f, .53f), 3.88f, Surface.Glow);
            Tile("Laser sight",signal,x,y,-2.18f,.5f,.095f,energy,.05f,Surface.Glow);
            Tile("Hot spot",signal,x,y,-2.23f,.21f,.05f,Color.white,.04f,Surface.Glow);
            Tile("Side lens", signal, x, y, -2.123f, .122f, .107f, energy, .036f, Surface.Glow);
            LightCard(signal,new Vector3(x,y,-2.28f),1.24f,.95f,energy,3);
            Tile("Laser height lines", root, x, y, -2.10f, .52f, .029f, Ceramic, .032f, Surface.Plate);
            for (int i = 0; i < 3; i++)
                Tile("Laser warning stencil", root, x - 3.0f + i * .33f, railY - n * .27f, -1.76f,
                    .068f, .23f, Amber, .034f, Surface.Plate)
                    .localRotation = Quaternion.Euler(0, 0, -27);
            return signal;
        }

        private (RamGate, Transform, Renderer, Transform, Transform) BuildRemotePiston(Transform root, RamGate ram)
        {
            float x = ram.X;
            float y = ram.Upper ? Ceiling - .39f : .39f;
            float statusY = ram.Upper ? Ceiling + .34f : -.34f;
            var head=CylinderKit(root,x,y);
            Tile("Ram status housing", root, x - .45f, statusY, -1.82f, .66f, .45f, Scupper, .18f);
            Renderer lamp = Tile("Ram route indicator", root, x - .45f, statusY, -1.926f,
                .33f, .24f, Amber, .038f, Surface.Glow).GetComponent<Renderer>();
            Transform extended = Child("Blocked cross", root), clear = Child("Clear horizontal mark", root);
            foreach (int side in new[] { -1, 1 })
                Tile("Cross stroke", extended, x - .45f, statusY, -1.952f, .029f, .181f, Ink, .021f)
                    .localRotation = Quaternion.Euler(0, 0, side * 40);
            Tile("Open stroke", clear, x - .45f, statusY, -1.952f, .18f, .032f, Ink, .021f);
            return (ram, head, lamp, extended, clear);
        }

        private Renderer[] DrawBypassTouchpoints(Transform root)
        {
            var lamps = new Renderer[2];
            for (int i = 0; i < lamps.Length; i++)
            {
                float x = BypassContact + (i - .5f) * .65f;
                Tile("Bypass contact seat", root, x, -.30f, -1.74f, .55f, .36f, Scupper, .13f);
                lamps[i] = Tile("Bypass contribution", root, x, -.30f, -1.824f, .44f, .105f, Frame, .04f, Surface.Glow)
                    .GetComponent<Renderer>();
                Label("Touchpoint owner", i == 0 ? "A" : "B", root, new Vector3(x, -.53f, -1.82f), .32f, Ceramic);
            }
            Pipe(root, new Vector3(BypassContact, -.64f, 2.1f), new Vector3(BypassContact + 5.8f, -.64f, 2.1f), .09f, Structural);
            return lamps;
        }

        private void DrawRemoteField(Transform root, InductionZone zone, float start, float end)
        {
            Vector3 lift = Quaternion.Euler(0, 0, Tilt) * Vector3.up;
            for (float at = zone.Start + .92f; at < end; at += 1.91f)
            {
                if (at < start) continue;
                Tile("Induction clamp", root, at, -.42f, 2.25f, .68f, .67f, BluedSteel, .82f);
                Arrow(root, "Electric field E", new Vector3(at, 1.24f, 1.46f), lift, Electric);
                foreach (int arm in new[] { -1, 1 })
                    Tile("Magnetic field into screen", root, at, 2.64f, 1.72f, .27f, .048f, Magnetic, .053f, Surface.Glow)
                        .localRotation = Quaternion.Euler(0, 0, arm * 45);
            }
            foreach (float edge in new[] { zone.Start, zone.End })
                if (edge >= start && edge <= end)
                    Tile("Field boundary post", root, edge, 1.42f, 2.47f, .13f, 3.80f, Electric, .18f, Surface.Glow);
        }

        private void DrawMaintenanceScenery(TrackChunk chunk, int index, float start, float end, WingKind kind, Color reveal)
        {
            float mid = (start + end) * .5f, length = end - start;
            Vector3 center = Quaternion.Euler(0, 0, -Tilt) * new Vector3(mid, -1, 29 + index % 2);
            Shape(PrimitiveType.Quad, "Distant shaft bay", chunk.Backdrop, center,
                new Vector3((index % 2 == 0 ? 1 : -1) * (length + 6.1f), 30, 1),
                Color.Lerp(Scupper, reveal, .49f), Surface.Backdrop);
            Tile("Rear floor tie", chunk.Root, mid, -3.88f, 6.75f, length, .57f, Structural, 1.25f);
            Tile("Rear lintel", chunk.Root, mid, 6.36f, 7.26f, length, .43f, Structural, .99f);
            for (float x = start + 4; x + 1.1f < end; x += 8.4f)
            {
                float height= ((int)x%2==0)?5.45f:-3.06f;
                Tile("Maintenance alcove",chunk.Root,x+2.6f,height,10.2f,4.3f,1.38f,Structural,.66f);
                for(int j=0;j<4;j++)
                    Tile("Recessed glass",chunk.Root,x+1.27f+j*.87f,height,9.82f,.77f,.69f,
                        j==index%4?Oxide:new Color(.76f,.48f,.21f),.06f,Surface.Glow);
                LightCard(chunk.Root,new Vector3(x+2.6f,height,9.66f),7,4,new Color(.95f,.54f,.21f,.61f));
                Tile("Service pier", chunk.Root, x, 1.06f, 7.1f, .63f, 10.1f, BluedSteel, .73f);
                SteelBeam(chunk.Root, "Rear brace", new Vector3(x, -3.70f, 7.07f), new Vector3(x + 5.1f, 4.54f, 7.07f),
                    .22f, .34f, Structural);
                if (kind == WingKind.Service)
                {
                    Pipe(chunk.Root, new Vector3(x - 2, 4.5f, 6.04f), new Vector3(x + 4, 4.5f, 6.04f), .21f, Oxide);
                    foreach (float cap in new[] { x - 2, x + 4 })
                        Tile("Pipe flange into header", chunk.Root, cap, 4.5f, 6.47f, .37f, .49f, Frame, .86f);
                    Tile("Pressure monitor", chunk.Root, x, 4.76f, 5.77f, .88f, .08f, reveal * .72f, .07f, Surface.Glow);
                }
                else if (kind == WingKind.Induction)
                {
                    Tile("Induction bus", chunk.Root, x, 2.3f, 6.05f, .69f, 3.76f, BluedSteel, .35f);
                    for (int coil = 0; coil < 5; coil++)
                        Tile("Distant coil window", chunk.Root, x, .77f + coil * .75f, 5.84f,
                            .44f, .067f, reveal * .63f, .041f, Surface.Glow);
                }
                else
                {
                    Tile("Gantry maintenance window", chunk.Root, x + 2.4f, 4.05f, 6.65f, 3.8f, .65f, Scupper, .31f);
                    Tile("Interior service light", chunk.Root, x + 2.4f, 4.26f, 6.46f, 3.53f, .063f, reveal * .69f, .063f, Surface.Glow);
                }
            }
        }

        private void DrawWingEntry(Transform root, Wing wing, int index, Color accent)
        {
            float x = wing.Start + .15f;
            Tile("Checkpoint floor plate", root, x + 2, -.04f, -.06f, 3.6f, .082f, Shell, 2.64f, Surface.Plate);
            Tile("Checkpoint safety stripe", root, x + 2, -.09f, -1.72f, 3.25f, .106f, Mint, .075f, Surface.Glow);
            BuildBaySign(root, x + 3.6f, 3.53f, 3.48f, (index + 1).ToString("00"), wing.English.ToUpperInvariant(), accent);
        }

        private void DrawWingLandmark(Transform parent, Wing wing, int index, float x)
        {
            Color light = index == 1 || index == 3 ? new Color(1, .68f, .37f) :
                index == 2 || index == 4 ? new Color(.60f, .65f, 1) : new Color(.56f, .88f, .95f);
            float y = index == 0 || index == 3 || index == 5 ? 6.8f : 5.5f;
            Tile("Fixed light support column", parent, x, y - 2, 4.7f, .34f, 5.9f, Structural, .42f);
            Tile("Fixed light support arm", parent, x, y, 1.7f, .27f, .24f, BluedSteel, 6.1f);
            Tile("Bounded lamp hood", parent, x, y - .24f, -1.14f, 2.2f, .38f, Frame, .8f);
            Tile("Light cell", parent, x, y - .42f, -1.18f, 1.84f, .052f, light, .59f, Surface.Glow);
            WorkshopSpot(parent, new Vector3(x, y - .45f, -1.45f), new Vector3(x + 2.1f, 1.25f, .2f), light, 2.6f, 15, 71);
            if (index == 0 || index == 5)
            {
                for (int frame = 0; frame < 3; frame++)
                {
                    float at = x - 4 + frame * 4.2f;
                    Tile("Suspended truss post", parent, at, 3.4f, 6.45f, .48f, 7.8f, Structural, .72f);
                    Tile("Truss end lock", parent, at, 5.95f, 5.98f, 1.05f, .85f, Frame, .45f);
                    SteelBeam(parent, "Suspended truss brace", new Vector3(at, .45f, 6.39f),
                        new Vector3(at + 3.7f, 6.38f, 6.39f), .24f, .32f, BluedSteel);
                }
            }
            else if (index == 1)
            {
                for (int tank = 0; tank < 3; tank++)
                {
                    float at = x - 4 + tank * 3.6f;
                    Shape(PrimitiveType.Cylinder, "Pressure reservoir", parent, new Vector3(at, 2.6f, 7),
                        new Vector3(2.5f, 2.85f, 2.5f), Oxide);
                    Pipe(parent, new Vector3(at, 5.4f, 7), new Vector3(at, 7.4f, 7), .22f, Shell);
                    Tile("Reservoir concrete foot", parent, at, -.38f, 7, 2.9f, .53f, Structural, 2.8f);
                }
            }
            else if (index == 3)
            {
                for (int weight = 0; weight < 3; weight++)
                {
                    float at = x - 4 + weight * 3.5f;
                    Pipe(parent, new Vector3(at, 1.1f, 6.5f), new Vector3(at, 7.6f, 6.5f), .14f, Shell);
                    Tile("Counterweight", parent, at, 2.3f + weight * 1.05f, 6.6f,
                        1.45f, 2.0f, Oxide, 1.15f);
                }
            }
            else if (wing.Kind == WingKind.Induction)
                DeviceRing(parent, new Vector3(x + 3.9f, 1.2f, 8.2f), 2.55f, light, index == 2 ? 10 : -8);
        }
    }
}

