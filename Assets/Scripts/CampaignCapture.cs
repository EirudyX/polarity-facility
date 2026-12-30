using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using System.IO;
namespace PolarityFacility
{
    public sealed class CampaignCapture : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Check()
        {
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campaignCapture")>=0)
                new GameObject("Campaign capture").AddComponent<CampaignCapture>();
        }
        IEnumerator Shot(string name,float delay=1.2f)
        {
            yield return new WaitForSecondsRealtime(delay);
            string file=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/"+name+".png"));
            ScreenCapture.CaptureScreenshot(file);
            yield return new WaitForSecondsRealtime(.4f);
            Debug.Log("CAPTURE "+name+" "+SceneManager.GetActiveScene().name);
        }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            yield return Shot("terminal");
            var navigation=FindFirstObjectByType<LevelNavigation>();
            navigation.ShowDemoList();
            yield return Shot("lab-menu",.6f);
            navigation.ShowLevelSelect();
            navigation.sections=true;
            yield return Shot("station-menu",.6f);
            navigation.ShowChapters();
            yield return Shot("chapters");
            SceneManager.LoadScene("LastTrain");
            yield return Shot("first-hud",3);
            SceneManager.LoadScene(CollapseRun.SceneName);
            yield return Shot("slide-hud",2);
            SceneManager.LoadScene(DetachPodRun.SceneName);
            yield return Shot("rover-hud",2);
            FindFirstObjectByType<DetachPodRun>().BeginDrive(false);
            yield return Shot("rover-drive",1.3f);
            LevelNavigation.ReturnToLevels();
            yield return new WaitForSecondsRealtime(.5f);
            FindFirstObjectByType<LevelNavigation>().Launch(2);
            yield return Shot("flux-start",2);
            var r=FindFirstObjectByType<SampleRelay>();
            // Place both riders above their own sockets. The production dock logic
            // must lower the doors, count both seats and start the drop itself.
            if(!r){Debug.LogError("Relay missing");Application.Quit(2);yield break;}
            for(int i=0;i<2;i++)
            {
                r.balls[i].linearVelocity=Vector3.zero;
                r.balls[i].position=r.sockets[i].position+Vector3.up*.45f;
                r.balls[i].constraints=RigidbodyConstraints.FreezeAll;
            }
            yield return new WaitForSeconds(1);
            if(!r.Open)Debug.LogError("Double deck occupancy failed");
            for(int i=0;i<2;i++) r.balls[i].position=r.sockets[i].position-Vector3.up*.36f;
            yield return Shot("flux-drop",.5f);
            yield return Shot("flux-reverse",8);
            var course=FindFirstObjectByType<ReverseCourse>();
            if(!course){Debug.LogError("Reverse not loaded");Application.Quit(3);yield break;}
            Vector3 previous=course.balls[1].position;
            course.balls[1].position=previous+Vector3.forward;
            course.balls[0].position=Vector3.down*12;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            if(course.balls[0].position.y< -6 || Vector3.Distance(course.balls[1].position,previous)<.5f)
                Debug.LogError("Individual respawn failed");
            else Debug.Log("PASS dual docking, transfer and single respawn");
            course.Restart(0);
            if(Vector3.Distance(course.balls[1].position,previous)>.45f)Debug.LogError("Dual restart failed");
            else Debug.Log("PASS dual restart");
            for(int stage=1;stage<=3;stage++)
            {
                course.Restart(stage);
                yield return Shot("flux-stage-"+stage,1.55f);
            }
            LevelNavigation.ReturnToLevels();
            yield return Shot("return");
            if(!FindFirstObjectByType<LevelNavigation>() || !Cursor.visible)Debug.LogError("Return failed");
            Application.Quit();
        }
    }
}
