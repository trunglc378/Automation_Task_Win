using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Automation;

namespace Automation.Infrastructure
{
    // Read the accessibility tree exposed by Chrome. Never scan other browser windows.
    public static class ChromeAccess
    {
        public static bool MatchesTab(string name,string stamp)
        {
            if(String.IsNullOrWhiteSpace(name)) return false;
            return MacroWindow.Fingerprint("chrome",name.Trim()+" - Google Chrome")==stamp;
        }

        static void Scan(AutomationElement parent,List<AutomationElement> items,bool tabs,
                         int depth,ref int budget,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if(depth>20 || budget<=0) return;
            var walker=TreeWalker.ControlViewWalker;
            for(var child=walker.GetFirstChild(parent);child!=null;child=walker.GetNextSibling(child))
            {
                token.ThrowIfCancellationRequested();
                if(--budget<=0) return;
                var type=child.Current.ControlType;
                if(type==ControlType.Document)
                {
                    if(!tabs && !child.Current.IsOffscreen) items.Add(child);
                    continue;
                }
                if(type==ControlType.TabItem)
                {
                    if(tabs) items.Add(child);
                    continue;
                }
                if(type==ControlType.Button || type==ControlType.Edit || type==ControlType.MenuItem) continue;
                Scan(child,items,tabs,depth+1,ref budget,token);
                if(budget<=0) return;
            }
        }

        public static bool SelectTab(MacroWindow window,string expected,CancellationToken token)
        {
            try
            {
                if(!window.IsChrome || !window.Focused()) return false;
                var tabs=new List<AutomationElement>();
                int budget=750;
                Scan(AutomationElement.FromHandle(window.Handle),tabs,true,0,ref budget,token);
                if(budget<=0) return false;
                AutomationElement found=null;
                foreach(var tab in tabs)
                {
                    if(!MatchesTab(tab.Current.Name,expected)) continue;
                    if(found!=null) return false;
                    found=tab;
                }
                object pattern;
                if(found==null) return false;
                if(!found.TryGetCurrentPattern(SelectionItemPattern.Pattern,out pattern)
                    && !found.TryGetCurrentPattern(InvokePattern.Pattern,out pattern)) return false;
                if(!window.Focused() || !MatchesTab(found.Current.Name,expected)) return false;
                token.ThrowIfCancellationRequested();
                if(pattern is SelectionItemPattern) ((SelectionItemPattern)pattern).Select();
                else ((InvokePattern)pattern).Invoke();
                return true;
            }
            catch(OperationCanceledException) { throw; }
            catch(Exception) { return false; }
        }

        public static InvokePattern FindLink(MacroWindow window,string name,CancellationToken token)
        {
            if(!window.IsChrome || !window.Focused()) return null;
            int budget=750;
            var docs=new List<AutomationElement>();
            Scan(AutomationElement.FromHandle(window.Handle),docs,false,0,ref budget,token);
            if(budget<=0 || docs.Count!=1) return null;
            token.ThrowIfCancellationRequested();
            var links=docs[0].FindAll(TreeScope.Descendants,new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Hyperlink),
                new PropertyCondition(AutomationElement.NameProperty,name)));
            token.ThrowIfCancellationRequested();
            object pattern;
            if(links.Count!=1 || links[0].Current.IsOffscreen || !links[0].Current.IsEnabled ||
                !links[0].TryGetCurrentPattern(InvokePattern.Pattern,out pattern)) return null;
            return (InvokePattern)pattern;
        }
    }
}
