using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Independent UI audio: no native engine changes, no system-wide volume changes.
public partial class Campaign {
    readonly System.Windows.Forms.Timer musicTimerV016 = new() { Interval = 400 };
    readonly Button musicButtonV016 = new();
    bool musicEnabledV016 = true, musicOpenV016, musicFaultV016, musicDisposedV016;
    int musicVolumeV016 = 25;
    string musicLastErrorV016 = "";
    const string MusicAliasV016 = "edocampanha_menu_audio";
    string MusicSettingsV016 => Path.Combine(Home,"menu-audio-v016.txt");
    string MusicFileV016 => Path.Combine(Path.GetDirectoryName(configPath)!,"audio","menu.mp3");
    static readonly string[] MusicEngineNamesV016 = {"EDOPro", "EDOPro-campanha", "EDOPro-campanha-persistente", "EDOPro-campanha-editorfix", "ygoprodll", "ygopro"};
    [DllImport("winmm.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern uint mciSendStringW(string command, StringBuilder? response, int size, IntPtr callback);
    static uint MusicCommandV016(string command) => mciSendStringW(command,null,0,IntPtr.Zero);
    static string MusicModeV016() {
        var sb=new StringBuilder(64);
        return mciSendStringW("status "+MusicAliasV016+" mode",sb,sb.Capacity,IntPtr.Zero)==0?sb.ToString().Trim().ToLowerInvariant():"error";
    }
    static bool MusicEngineRunningV016() {
        foreach(var name in MusicEngineNamesV016) {
            var processes=Process.GetProcessesByName(name);
            try { if(processes.Length>0)return true; }
            finally { foreach(var p in processes)p.Dispose(); }
        }
        return false;
    }
    internal static bool MenuMusicAllowedV016(bool enabled,bool engineRunning) => enabled&&!engineRunning;
    internal static void MusicSelfTestV016() {
        if(!MenuMusicAllowedV016(true,false)||MenuMusicAllowedV016(true,true)||MenuMusicAllowedV016(false,false)||MenuMusicAllowedV016(false,true))throw new Exception("Audio: falha na regra de mute.");
    }
    void MusicReadV016(){try{var lines=File.ReadAllLines(MusicSettingsV016);if(lines.Length>0)musicEnabledV016=lines[0]!="0";if(lines.Length>1&&int.TryParse(lines[1],out int value))musicVolumeV016=Math.Clamp(value,5,100);}catch{}}
    void MusicSaveV016(){try{Directory.CreateDirectory(Home);File.WriteAllLines(MusicSettingsV016,new[]{musicEnabledV016?"1":"0",musicVolumeV016.ToString()});}catch{}}
    Control BuildMusicButtonV016(){
        MusicReadV016();
        EDOTheme.Button(musicButtonV016);musicButtonV016.Dock=DockStyle.Top;musicButtonV016.Height=40;musicButtonV016.TextAlign=ContentAlignment.MiddleLeft;musicButtonV016.Text="♪  Música";
        var menu=new ContextMenuStrip();
        foreach(int volume in new[]{10,25,50,75,100}){int v=volume;menu.Items.Add("Volume: "+v+"%",null,(_,_)=>{musicVolumeV016=v;MusicSaveV016();if(musicOpenV016)try{MusicCommandV016("setaudio "+MusicAliasV016+" volume to "+v*10);}catch{};MusicTickV016();});}
        menu.Items.Add("Créditos da música",null,(_,_)=>MessageBox.Show(this,"Faixa padrão: Cipher — Kevin MacLeod (incompetech.com)\nCC BY 3.0 (cópia Wikimedia)\nhttps://creativecommons.org/licenses/by/3.0/\n\nA faixa pode ser substituída em Campanha/audio/menu.mp3.","Trilha sonora"));
        musicButtonV016.ContextMenuStrip=menu;
        musicButtonV016.Click+=(_,_)=>{musicEnabledV016=!musicEnabledV016;musicFaultV016=false;musicLastErrorV016="";MusicSaveV016();MusicTickV016();};
        Shown+=(_,_)=>{MusicTickV016();musicTimerV016.Start();};
        musicTimerV016.Tick+=(_,_)=>MusicTickV016();
        FormClosed+=(_,_)=>{musicDisposedV016=true;musicTimerV016.Stop();musicTimerV016.Dispose();MusicCloseV016();menu.Dispose();};
        return musicButtonV016;
    }
    void MusicCloseV016(){if(!musicOpenV016)return;try{MusicCommandV016("close "+MusicAliasV016);}catch{}finally{musicOpenV016=false;}}
    void MusicLabelV016(string text,string hint){if(musicButtonV016.IsDisposed)return;if(musicButtonV016.Text!=text)musicButtonV016.Text=text;dashboardTips.SetToolTip(musicButtonV016,hint+" | Clique: ligar/desligar. Botão direito: volume.");}
    void MusicTickV016(){
        if(musicDisposedV016||IsDisposed||Disposing)return;
        try{
            bool game=MusicEngineRunningV016();
            if(!MenuMusicAllowedV016(musicEnabledV016,game)){
                if(musicOpenV016){var mode=MusicModeV016();if(mode=="playing"&&MusicCommandV016("pause "+MusicAliasV016)!=0)MusicCloseV016();else if(mode=="error"||mode=="seeking")MusicCloseV016();}
                MusicLabelV016(!musicEnabledV016?"♪  Música: OFF":"♪  Música: auto mute",!musicEnabledV016?"Desativada manualmente":"EDOPro em execução");return;
            }
            if(musicFaultV016){MusicLabelV016("♪  Áudio indisponível",musicLastErrorV016);return;}
            if(!File.Exists(MusicFileV016)){MusicLabelV016("♪  Sem música","Arquivo audio/menu.mp3 ausente");return;}
            if(!musicOpenV016){
                uint result=MusicCommandV016("open \""+MusicFileV016+"\" type mpegvideo alias "+MusicAliasV016);
                if(result!=0)throw new Exception("Não foi possível abrir o MP3 (MCI "+result+").");
                musicOpenV016=true;
                // Fail silent if volume is unsupported, rather than starting at full volume.
                if(MusicCommandV016("setaudio "+MusicAliasV016+" volume to "+musicVolumeV016*10)!=0)throw new Exception("Controle de volume não disponível.");
            }
            var current=MusicModeV016();
            if(current=="paused"){
                if(MusicCommandV016("resume "+MusicAliasV016)!=0&&MusicCommandV016("play "+MusicAliasV016)!=0)throw new Exception("Falha ao retomar áudio.");
            } else if(current=="stopped"||current=="open"){
                if(MusicCommandV016("play "+MusicAliasV016+" from 0")!=0)throw new Exception("Falha ao reproduzir áudio.");
            }else if(current=="error")throw new Exception("Falha na consulta do áudio.");
            MusicLabelV016("♪  Música: ON ("+musicVolumeV016+"%)","Trilha da campanha");
        }catch(Exception e){MusicCloseV016();musicFaultV016=true;musicLastErrorV016=e.Message;MusicLabelV016("♪  Áudio indisponível",musicLastErrorV016);}
    }
}
