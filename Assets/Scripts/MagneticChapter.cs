using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace PolarityFacility
{
    // Bind only the two scenes from the imported project.
    public sealed class MagneticChapter : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Enter;
            SceneManager.sceneLoaded += Enter;
        }
        static void Enter(Scene scene, LoadSceneMode mode)
        {
            if(scene.name=="SampleScene" || scene.name=="ReverseCharge")
                new GameObject("Chapter 03").AddComponent<MagneticChapter>();
        }
        ReverseCourse end;
        Font font;
        void Start()
        {
            end=FindFirstObjectByType<ReverseCourse>();
            font=LevelNavigation.FindChineseFont();
        }
        void OnDestroy()
        {
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            if(font) Destroy(font);
        }
        void Update()
        {
            if(!RelayDrop.Active && (Input.GetKeyDown(KeyCode.Escape) || (end && end.Completed && LevelNavigation.Confirm)))
                LevelNavigation.ReturnToLevels();
        }
        void OnGUI()
        {
            if(RelayDrop.Active)return;
            var saved=LevelNavigation.BeginScaledGUI();
            bool help=Time.timeSinceLevelLoad<5 || Input.GetKey(KeyCode.H);
            bool done=end && end.Completed;
            var box=new Rect(264,help?71:12,592,help?62:27);
            if(!help && !done)box=new Rect(906,64,194,27);
            FacilityConsole.Fill(box,new Color(.012f,.04f,.07f,.91f));
            GUI.Label(box,done?"第三关完成    /    Enter  返回选关":help?
                "A    WASD 移动    鼠标转向    E 切极    Q 消磁        /        B    方向键移动    IJKL 转向\n右 Shift 切极    右 Ctrl 消磁     ·     手柄 X / A     ·     R 重试     H 帮助     Esc 选关":
                "03    /    H  帮助     Esc  选关",FacilityConsole.TextStyle(font,13,FacilityConsole.Cyan,FontStyle.Bold,TextAnchor.MiddleCenter));
            GUI.matrix=saved;
        }
    }
}
