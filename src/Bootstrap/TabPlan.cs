using System;
using Automation.Domain;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    // Derive a replay plan without rewriting the recorded steps.
    public static class TabPlan
    {
        public static bool NewTab(string stamp)
        {
            return ChromeAccess.MatchesTab("Thẻ mới",stamp) || ChromeAccess.MatchesTab("Tab mới",stamp)
                || ChromeAccess.MatchesTab("New Tab",stamp);
        }

        static int ClickY(Step step)
        {
            if(step==null || !step.ValueTemplate.StartsWith("Click:",StringComparison.Ordinal)) return -1;
            var parts=step.ValueTemplate.Substring(6).Split(',');
            int y,dpi;
            if(parts.Length!=5 || !Int32.TryParse(parts[1],out y) || y<0 ||
                !Int32.TryParse(parts[4],out dpi) || dpi<=0) return -1;
            return (int)(y*96L/dpi);
        }

        public static string Command(Step current,Step next)
        {
            if(current==null || next==null) return null;
            var a=MacroSteps.Metadata(current);
            var b=MacroSteps.Metadata(next);
            if(a==null || b==null || a[2]==b[2]) return null;
            string name=current.Target.Application;
            if(!String.Equals(name,next.Target.Application,StringComparison.OrdinalIgnoreCase)) return null;
            if(!String.Equals(name,"Chrome",StringComparison.OrdinalIgnoreCase) &&
                !String.Equals(MacroWindow.ProcessAlias(name),"chrome",StringComparison.OrdinalIgnoreCase)) return null;
            if(a[3]=="Key" && (current.ValueTemplate=="Ctrl+Tab" || current.ValueTemplate=="Ctrl+Shift+Tab" ||
                (current.ValueTemplate.Length==6 && current.ValueTemplate.StartsWith("Ctrl+") && Char.IsDigit(current.ValueTemplate[5]))))
                return "SelectTab";
            if(a[3]!="Mouse" || ClickY(current)<0 || ClickY(current)>39) return null;
            if(NewTab(b[2]) && b[3]=="Mouse" && ClickY(next)>=40 && ClickY(next)<=84) return "Ctrl+T";
            return "SelectTab";
        }

        public static string[] Build(Step[] steps)
        {
            var result=new string[steps.Length];
            for(int i=0;i+1<steps.Length;i++)
            {
                if(result[i]!=null) continue;
                result[i]=Command(steps[i],steps[i+1]);
                if(result[i]=="Ctrl+T") result[i+1]="Ctrl+L";
            }
            return result;
        }
    }
}
