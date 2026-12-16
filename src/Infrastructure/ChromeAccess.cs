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

        public static string RecordLink(string name,string url)
        {
            Uri uri;
            if(!String.IsNullOrEmpty(url) && url.Length<=512 && IsUrl(url) &&
                Uri.TryCreate(url,UriKind.Absolute,out uri) && uri.UserInfo=="" &&
                uri.Query=="" && uri.Fragment=="" && uri.Host!="" && uri.AbsolutePath!="/")
                return url;
            if(String.IsNullOrWhiteSpace(name) || name.Length>256 || IsUrl(name.Trim()) ||
                name.Trim()!=name || Array.Exists(name.ToCharArray(),Char.IsControl)) return null;
            return name;
        }

        // Called off the input hook. Only accept a link inside the approved Chrome document.
        internal static string LinkAt(MacroWindow window,string stamp,int x,int y)
        {
            try
            {
                if(!window.Focused() || window.CurrentStamp()!=stamp || MacroWindow.RootAt(x,y)!=window.Handle) return null;
                var node=AutomationElement.FromPoint(new System.Windows.Point(x,y));
                var root=AutomationElement.FromHandle(window.Handle);
                string link=null;
                bool document=false;
                for(int i=0;i<40 && node!=null;i++,node=TreeWalker.ControlViewWalker.GetParent(node))
                {
                    if(System.Windows.Automation.Automation.Compare(node,root))
                        return document && window.Focused() && window.CurrentStamp()==stamp ? link:null;
                    var type=node.Current.ControlType;
                    if(type==ControlType.Edit || node.Current.IsPassword || type==ControlType.Button) return null;
                    if(type==ControlType.Document) { if(link==null) return null; document=true; }
                    if(type==ControlType.Hyperlink && node.Current.IsEnabled && !node.Current.IsOffscreen)
                    {
                        object pattern;
                        if(!node.TryGetCurrentPattern(InvokePattern.Pattern,out pattern)) return null;
                        link=RecordLink(node.Current.Name,node.GetCurrentPropertyValue(ValuePattern.ValueProperty) as string);
                    }
                }
            }
            catch(Exception) { }
            return null;
        }

        static bool IsUrl(string value)
        {
            return value.StartsWith("https://",StringComparison.OrdinalIgnoreCase) ||
                   value.StartsWith("http://",StringComparison.OrdinalIgnoreCase);
        }

        public static bool LinkMatches(string expected,string name,string url)
        {
            return !String.IsNullOrWhiteSpace(expected) && expected==(IsUrl(expected)?url:name);
        }

        public static bool StartsOnImage(int x,int y)
        {
            var node=AutomationElement.FromPoint(new System.Windows.Point(x,y));
            for(int n=0;n<12 && node!=null;n++,node=TreeWalker.ControlViewWalker.GetParent(node))
            {
                var type=node.Current.ControlType;
                if(type==ControlType.Image) return true;
                if(type==ControlType.Document || type==ControlType.Text) break;
            }
            return false;
        }

        // Chromium can return a range at the wrong offset for a document-wide search.
        // Search from each matching static text node and verify the actual range.
        internal static System.Windows.Automation.Text.TextPatternRange FindPhrase(
            AutomationElement document,TextPattern text,string phrase,CancellationToken token)
        {
            var range=text.DocumentRange.FindText(phrase,false,false);
            if(range!=null && range.GetText(phrase.Length+1)==phrase) return range;
            token.ThrowIfCancellationRequested();
            var nodes=document.FindAll(TreeScope.Descendants,new PropertyCondition(
                AutomationElement.ControlTypeProperty,ControlType.Text));
            foreach(AutomationElement node in nodes)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if(!(node.Current.Name??"").Contains(phrase)) continue;
                    var local=text.RangeFromChild(node);
                    if(local==null) continue;
                    range=local.FindText(phrase,false,false);
                    if(range!=null && range.GetText(phrase.Length+1)==phrase) return range;
                }
                catch(ElementNotAvailableException) { continue; }
            }
            return null;
        }

        public static void SelectPhrase(MacroWindow window,string stamp,string phrase,CancellationToken token)
        {
            if(!window.IsChrome || !window.Focused() || window.CurrentStamp()!=stamp || String.IsNullOrWhiteSpace(phrase))
                throw new InvalidOperationException("Mở đúng trang Chrome để chọn văn bản.");
            int budget=750;
            var docs=new List<AutomationElement>();
            Scan(AutomationElement.FromHandle(window.Handle),docs,false,0,ref budget,token);
            object raw;
            if(budget<=0 || docs.Count!=1 || !docs[0].TryGetCurrentPattern(TextPattern.Pattern,out raw))
                throw new InvalidOperationException("Chrome chưa cung cấp văn bản trang. Chờ tải xong rồi thử lại.");
            var text=(TextPattern)raw;
            var range=FindPhrase(docs[0],text,phrase,token);
            if(range==null)
                throw new InvalidOperationException("Không tìm thấy cụm chữ chính xác. Kiểm tra dấu, khoảng trắng và trang đang mở.");
            token.ThrowIfCancellationRequested();
            if(!window.Focused() || window.CurrentStamp()!=stamp) throw new InvalidOperationException("Đã đổi tab.");
            if(range.GetBoundingRectangles().Length==0) range.ScrollIntoView(false);
            token.ThrowIfCancellationRequested();
            if(!window.Focused() || window.CurrentStamp()!=stamp) throw new InvalidOperationException("Đã đổi tab.");
            range.Select();
            var selection=text.GetSelection();
            if(selection.Length!=1 || selection[0].GetText(phrase.Length+1)!=phrase)
                throw new InvalidOperationException("Chrome chưa chọn đúng cụm chữ. Hãy thử lại.");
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
                new PropertyCondition(IsUrl(name)?ValuePattern.ValueProperty:AutomationElement.NameProperty,name)));
            token.ThrowIfCancellationRequested();
            object pattern;
            if(links.Count!=1 || links[0].Current.IsOffscreen || !links[0].Current.IsEnabled ||
                !links[0].TryGetCurrentPattern(InvokePattern.Pattern,out pattern)) return null;
            string url=IsUrl(name)?links[0].GetCurrentPropertyValue(ValuePattern.ValueProperty) as string:null;
            if(!LinkMatches(name,links[0].Current.Name,url)) return null;
            return (InvokePattern)pattern;
        }
    }
}
