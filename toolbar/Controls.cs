using System;
using System.Collections.Generic;

// The platform adapter supplies accessible names in document order.
public static class ControlsPolicy {
    public static int Find(List<string> names, string action) {
        string[] choices;
        switch(action) {
            case "Mic": choices = new[]{"Turn off dictation","Stop dictation","Dictate","Voice dictation"}; break;
            case "Send": choices = new[]{"Stop and send","Send","Send message"}; break;
            case "Read": choices = new[]{"Stop reading","Read aloud"}; break;
            default: return -1;
        }
        foreach(string label in choices) {
            int index = names.LastIndexOf(label);
            if(index<0) continue;
            if(label!="Read aloud" && names.IndexOf(label)!=index) return -1;
            return index;
        }
        return -1;
    }
    public static void Test() {
        Check("Mic",0,"Dictate","Send");
        Check("Mic",1,"Dictate","Turn off dictation");
        Check("Mic",0,"Stop dictation","Stop and send");
        Check("Send",1,"Stop dictation","Stop and send");
        Check("Send",-1,"Stop","Queue message","Send to agent");
        Check("Send",-1,"Send","Send");
        Check("Send",1,"Dictate","Send");
        Check("Read",2,"Read aloud","Send","Read aloud");
        Check("Read",0,"Stop reading","Read aloud");
        Check("Read",-1,"Read replies aloud");
        Check("Mic",-1,"Cancel dictation");
    }
    static void Check(string action,int expected,params string[] names) {
        if(Find(new List<string>(names),action)!=expected) throw new Exception(action);
    }
}
