using System;
using System.Collections.Generic;
public static class ControlsPolicy {
 public static int Unique(List<string> names,params string[] options) {
    int hit=-1;
    for(int i=0;i<names.Count;i++) foreach(string o in options)
        if(String.Equals(names[i],o,StringComparison.OrdinalIgnoreCase)){
            if(hit!=-1)return -2;
            hit=i;
        }
    return hit;
 }
 public static int Start(List<string> n){return Unique(n,"Dictate","Start dictation","Voice dictation","Voice input","Start voice input");}
 public static int Stop(List<string> n){return Unique(n,"Stop dictation","Turn off dictation");}
 public static int Send(List<string> n){return Unique(n,"Send","Send message");}
 public static void Test(){
    var n=new List<string>{"Dictate","Send","Stop and send","Send to agent"};
    Check(Start(n)==0 && Send(n)==1 && Stop(n)==-1);
    n.Add("Send message");Check(Send(n)==-2);
    Check(Stop(new List<string>{"Stop dictation"})==0);
    Check(Start(new List<string>{"Start voice conversation"})==-1);
    var t=new Take();t.Begin("a","before");t.Update("a","before",true,false);
    Check(t.Recording);t.Update("a","before",false,true);Check(!t.Ready);
    t.Update("a","draft",false,false);Check(t.Ready);
    t.Update("b","draft",false,false);Check(!t.Ready);
    t.Begin("b","");t.Update("b","",false,false);Check(!t.Ready);
    t.Update("b","",true,false);t.Update("b","",false,false);Check(!t.Ready);
    t.Update("b","review",false,false);Check(t.Ready);t.Reset();Check(!t.Ready);
 }
 static void Check(bool ok){if(!ok)throw new Exception("Toolbar policy failed");}
}
public sealed class Take {
 string owner,before;
 DateTime limit;
 public bool Recording,Waiting,Ready;
 public void Reset(){owner=null;observed=false; Recording=Waiting=Ready=false;}
 public void Begin(string id,string draft){Reset();owner=id;before=draft;Waiting=true;limit=DateTime.UtcNow.AddSeconds(12);}
 public void Update(string id,string draft,bool recording,bool transcribing){
    if(owner==null)return;
    if(owner!=id || id==null || draft==null){Reset();return;}
    if(recording){observed=true;Recording=true;Waiting=Ready=false;limit=DateTime.UtcNow.AddSeconds(90);return;}
    if(Recording){Recording=false;Waiting=true;limit=DateTime.UtcNow.AddSeconds(90);}
    if(Waiting && DateTime.UtcNow>limit){Reset();return;}
    if(transcribing){Ready=false;Waiting=true;return;}
    if(Ready && String.IsNullOrWhiteSpace(draft)){Reset();return;}
    if(Waiting && draft!=before && !String.IsNullOrWhiteSpace(draft) && observed){Ready=true;Waiting=false;}
 }
 bool observed;
}