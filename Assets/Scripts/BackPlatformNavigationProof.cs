using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        static string savedStation;
        static int menuVisits;
        static void CountMenu(Scene scene,LoadSceneMode mode)
        {
            if(scene.name=="LevelMenu")menuVisits++;
        }
        // A cycle uses three real scene loads: enter, restart and return.
        // The menu's existing -platformProof path re-enters BackPlatform.
        IEnumerator NavigationReview(string path)
        {
            void KeyEdge(KeyCode key,int nextStage)
            {
                proofReload=nextStage;
                Check(Navigation(k=>k==key),"QA-01 key "+key);
            }
            void VerifyCampaign()
            {
                Check(PlayerPrefs.GetString(Key)==savedStation,"QA-01 campaign overwritten "+proofReload);
                Check(practice==0&&s.step[7]==1&&s.ring[0]==0&&s.items==37&&Done(4)&&Done(5)&&Done(6),"QA-01 lost campaign progress");
            }
            void LocalRetry(int station)
            {
                int stage=proofReload;
                KeyEdge(KeyCode.F6,stage);
                Check(resetAsk&&localReset==station,"QA-01 retry scope "+station);
                string baseline=PlayerPrefs.GetString(Key);
                KeyEdge(KeyCode.Escape,stage);
                Check(!resetAsk&&PlayerPrefs.GetString(Key)==baseline,"QA-01 retry cancel");
                KeyEdge(KeyCode.F6,stage);KeyEdge(KeyCode.Y,stage);
                Check(!resetAsk&&s.step[station]==0&&s.items==37&&Done(4)&&Done(5)&&Done(6),"QA-01 retry progress "+station);
            }
            Physics.SyncTransforms();AtRest(36);
            Check(Key=="BackPlatform.Proof"&&SaveSlot(false,false)=="BackPlatform.Save.1"&&
                SaveSlot(false,true)!=Key&&SaveSlot(false,true)!=SaveSlot(false,false),"QA-01 independent save slots");
            if(proofReload==0)
            {
                if(trial)
                {
                    Check(!Done(0),"QA-01 trial entry");
                    if(southHud)yield return ReviewShot(path+"qa-trial.png");
                    KeyEdge(KeyCode.F8,0);
                    Check(resetAsk&&localReset<0,"QA-01 trial reset prompt");
                    if(southHud)yield return ReviewShot(path+"qa-trial-reset.png");
                    KeyEdge(KeyCode.Escape,0);
                    Check(!resetAsk,"QA-01 trial cancel");
                }
                menuVisits=0;
                SceneManager.sceneLoaded+=CountMenu;
                SouthState(false);yield return null;
                Stand(site[0]+Current(7).a,site[0]+Current(7).b);Finish(7);
                Stand(site[0]+Current(7).a,site[0]+Current(7).b);
                Check(Flipping,"QA-01 interrupted flip");
                savedStation=PlayerPrefs.GetString(Key);
                timer=duration*.5f;yield return null;
                KeyEdge(KeyCode.Escape,1);yield break;
            }
            if(proofReload>=1&&proofReload<=18)
            {
                int test=(proofReload-1)/3+1;
                var keys=new[]{KeyCode.F2,KeyCode.F3,KeyCode.F4,KeyCode.F9,KeyCode.F10,KeyCode.F11};
                Check(menuVisits==1,"QA-01 expected one menu visit");
                switch((proofReload-1)%3)
                {
                    case 0:
                        VerifyCampaign();
                        KeyEdge(keys[test-1],proofReload+1);
                        yield break;
                    case 1:
                        Check(practice==test&&s.step[test]==0&&Open(test),"QA-01 practice start "+test);
                        if(trial&&southHud)yield return ReviewShot(path+"qa-practice-"+test+".png");
                        Play(test);Save();
                        Check(Done(test)&&PlayerPrefs.GetString(Key)==savedStation,"QA-01 practice completion "+test);
                        KeyEdge(KeyCode.F6,proofReload+1);yield break;
                    default:
                        Check(practice==test&&!Done(test)&&s.step[test]==0&&s.home[0]==test&&s.home[1]==test,"QA-01 practice reset "+test);
                        Check(s.items==0&&PlayerPrefs.GetString(Key)==savedStation,"QA-01 practice isolation "+test);
                        Debug.Log("PASS QA-01 "+keys[test-1]+" solved, F6 restored "+names[test]+", returning via Esc");
                        KeyEdge(KeyCode.Escape,proofReload+1);yield break;
                }
            }
            if(proofReload==19)
            {
                VerifyCampaign();
                Check(grounded[0]&&grounded[1]&&zone==7,"QA-01 campaign station");
                LocalRetry(7);
                Debug.Log("PASS QA-01 restored all six visits; cancelled and confirmed local station retry");
                SouthState(true,1);s.items=37;Save();yield return null;
                Stand(MidStop+V.left*4,MidStop+V.right*4);
                for(int n=0;n<45;n++)Tow(V.forward,V.zero,.04f);
                Check(lane==8&&rail>0,"QA-01 regroup setup");
                Check(!Regroup(true,false)&&!Regroup(true,false)&&!retry[0]&&lane==8,"QA-01 regroup cancel");
                Check(!Regroup(false,true)&&Regroup(true,false),"QA-01 regroup confirm");
                Physics.SyncTransforms();AtRest(40);
                Check(lane<0&&!heldByMachine&&!relay&&s.step[8]==1&&s.items==37,"QA-01 regroup relay");
                Stand(MidStop+V.left*4,MidStop+V.right*4);
                for(int n=0;n<96;n++)Tow(Leader==0?Tangent:V.zero,Leader==1?Tangent:V.zero,.04f);
                Check(leg==1&&lane==8,"QA-01 mid relay exit");
                yield return null;KeyEdge(KeyCode.Escape,20);yield break;
            }
            if(proofReload==20)
            {
                Check(menuVisits==2&&s.step[8]==1&&lane<0&&!relay&&zone==8,"QA-01 interrupted relay reload");
                LocalRetry(8);
                Check(s.step[7]==2&&s.ring[0]==2&&s.ring[1]==2&&s.ring[2]==2,"QA-01 train retry preserves flip");
                yield return null;KeyEdge(KeyCode.Escape,21);yield break;
            }
            Check(menuVisits==3&&s.step[8]==0&&s.items==37&&Open(8)&&grounded[0]&&grounded[1],"QA-01 resume hub");
            SceneManager.sceneLoaded-=CountMenu;
            savedStation=null;
            if(southHud)yield return ReviewShot(path+"qa-resumed-hub.png");
            FinishSouth("QA-01 three real menu visits, six exercises, regroup and local reset");
        }
    }
}
