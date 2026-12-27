using UnityEngine;

namespace PolarityFacility
{
    // 手感 / 打击反馈：事件 → 特效、震屏、闪白、FOV punch、顿帧（hit-stop）的映射。
    public sealed partial class DetachPodRun
    {
        private bool fxFaulting;

        private void Flash(Color color, float alpha)
        {
            if (reducedMotion) return;
            flashColor = color;
            flashAlpha = Mathf.Max(flashAlpha, alpha);
        }

        private void Shake(float amount) { if (!reducedMotion) camShake = Mathf.Max(camShake, amount); }

        private void SyncFxBaseline()
        {
            fxInit = true;
            fxNear = course.NearMisses;
            fxBatteries = course.BatteriesTaken;
            fxDashes = course.DashesUsed;
            fxCracks = course.CracksSmashed;
            fxCheckpoint = course.CheckpointIndex;
            fxSharp = course.SharpTurned;
            fxFinished = course.Finished;
            fxFaulting = course.Fault != null;
            for (int i = 0; i < 2; i++)
            {
                fxSlots[i] = course.Balls[i].Slot;
                fxCharges[i] = course.Balls[i].Charge;
            }
        }

        private void TriggerFx()
        {
            if (!fxInit)
            {
                SyncFxBaseline();
                return;
            }
            if (course.EventCount == 1 && course.Events[0].Kind == DetachPodCourse.ActionKind.Respawn)
            {
                ResetActionPresentation();
                respawnFade = reducedMotion ? 0f : .72f;
                SyncAudioBaseline();
                SyncFxBaseline();
                Play(clipSnap, .32f, .76f);
                return;
            }

            // 槽位：吸附 / 脱槽 / 切极
            for (int cabin = 0; cabin < 2; cabin++)
            {
                DetachPodCourse.Ball ball = course.Balls[cabin];
                float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                if (ball.Slot >= 0 && fxSlots[cabin] < 0)
                {
                    Vector2 at = DetachPodCourse.SlotCenter(ball.Slot);
                    Vector3 slotWorld = ship.TransformPoint(new Vector3(cx + at.x, .16f, at.y));
                    Color c = ball.Slot == DetachPodCourse.SlotCharge ? ChargeColor :
                        ball.Slot == DetachPodCourse.SlotSteer ? SteerColor : CannonColor;
                    FxRing(slotWorld, c, .6f, 1.85f, .34f);
                    FxRing(slotWorld, new Color(1f, 1f, 1f, .55f), .3f, 1.2f, .22f);
                    FxFlash(slotWorld + Vector3.up * .35f, new Color(1f, 1f, 1f, .45f), new Vector2(.8f, .8f), .09f);
                    Shake(.07f);
                }
                else if (ball.Slot < 0 && fxSlots[cabin] >= 0)
                {
                    Vector3 pos = BallWorld(cabin) + Vector3.down * .18f;
                    FxPulse(pos, new Color(.72f, .9f, 1f, .5f), 1.15f, .22f);
                }
                if (ball.Charge != fxCharges[cabin])
                {
                    FxRing(BallWorld(cabin), ball.Charge > 0 ? ZoneLightPos : ZoneLightNeg, .45f, 1.7f, .3f, true);
                    Shake(.05f);
                }
                fxSlots[cabin] = ball.Slot;
                fxCharges[cabin] = ball.Charge;
            }

            ConsumeActionEvents();

            // 裂纹障碍撞碎
            if (course.CracksSmashed > fxCracks)
            {
                Vector3 center = ship.position + ship.forward * (DetachPodCourse.ShipNose + .25f) + Vector3.up * .25f;
                FxFlash(center, new Color(1f, .68f, .3f, .9f), new Vector2(2.7f, 2.0f), .16f);
                FxRing(center, new Color(1f, .62f, .25f, 1f), .8f, 3.5f, .36f, true);
                FxDebrisBurst(center, matFxShard, 10, 4.3f, Vector3.forward * .9f);
                FxDebrisBurst(center, matGold, 3, 3.2f, Vector3.forward * .6f);
                fovKick = Mathf.Max(fovKick, .55f);
                Shake(.62f);
                Flash(new Color(1f, .86f, .6f), .26f);
                hitStop = .09f;
            }
            fxCracks = course.CracksSmashed;

            // 电池
            if (course.BatteriesTaken > fxBatteries)
            {
                Vector3 pos = new Vector3(0f, 1.05f, course.Travel - 1.2f);
                FxRing(pos, GoldColor, .7f, 3.4f, .42f);
                FxRing(pos, WarmLight, .4f, 2.1f, .3f, true);
                FxFlash(pos, new Color(1f, .88f, .55f, .5f), new Vector2(1.6f, 1.6f), .16f);
                Flash(new Color(1f, .86f, .5f), .15f);
            }
            fxBatteries = course.BatteriesTaken;

            if (course.NearMisses > fxNear)
            {
                Vector3 p = ship.TransformPoint(new Vector3(0f, .6f, DetachPodCourse.ShipNose - .6f));
                FxRing(p, MintColor, .5f, 1.9f, .3f, true);
                Flash(new Color(.6f, 1f, .9f), .1f);
            }
            fxNear = course.NearMisses;

            if (course.DashesUsed > fxDashes)
            {
                FxDashBurst(ship.position + Vector3.back * 4.0f, new Color(1f, .72f, .42f, .9f));
                FxRing(ship.position + Vector3.back * 6.2f, new Color(1f, .8f, .55f, .7f), 1.2f, 3.6f, .3f, true);
                Shake(.2f);
                Flash(new Color(1f, .82f, .55f), .1f);
            }
            fxDashes = course.DashesUsed;

            if (course.SharpTurned && !fxSharp)
            {
                Vector3 p = ship.position + Vector3.up * .4f;
                FxRing(p, MintColor, 1.0f, 5.4f, .5f);
                FxRing(p, WarmLight, .6f, 3.2f, .36f, true);
                fovKick = Mathf.Max(fovKick, .8f);
                Shake(.75f);
                Flash(new Color(.72f, 1f, .9f), .26f);
                hitStop = .05f;
            }
            fxSharp = course.SharpTurned;

            if (course.CheckpointIndex > fxCheckpoint)
            {
                Vector3 p = ship.position + Vector3.up * .3f;
                FxRing(p, MintColor, 1.2f, 4.2f, .5f);
                FxRing(p, new Color(.7f, .95f, 1f, .8f), .6f, 2.6f, .34f);
                Flash(new Color(.7f, 1f, .95f), .12f);
            }
            fxCheckpoint = course.CheckpointIndex;

            // 失败
            if (course.Fault != null && !fxFaulting)
            {
                Vector3 p = ship.position + ship.forward * DetachPodCourse.ShipNose + Vector3.up * .4f;
                FxFlash(p, new Color(1f, .35f, .38f, .95f), new Vector2(3.0f, 2.4f), .22f);
                FxRing(p, WarnColor, .8f, 3.8f, .4f, true);
                FxDebrisBurst(p, matFxShard, 8, 3.4f, Vector3.back * .4f);
                Shake(.85f);
                Flash(new Color(1f, .3f, .34f), .42f);
                hitStop = .08f;
            }
            fxFaulting = course.Fault != null;

            if (course.Finished && !fxFinished)
            {
                Vector3 p = ship.position + Vector3.up * .4f;
                FxRing(p, WarmLight, 1.4f, 8.2f, .7f);
                FxRing(p, GoldColor, 1.0f, 5.6f, .55f, true);
                FxDebrisBurst(p + Vector3.forward * 3f, matFxShard, 10, 4.4f, Vector3.forward * .8f);
                FxDebrisBurst(p + Vector3.forward * 3f, matGold, 6, 4.0f, Vector3.forward * .7f);
                fovKick = Mathf.Max(fovKick, .9f);
                Shake(.8f);
                Flash(new Color(1f, .95f, .82f), .55f);
            }
            fxFinished = course.Finished;
        }
    }
}
