using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using Solitaire.Core;
namespace Solitaire.Wpf;

sealed class TablePeer(TableSurface owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore() => "Solitaire card table";
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var b = owner.Board;
        var list = new List<AutomationPeer>();
        if (owner.Cleared)
            return list;
        foreach (var p in b.Places())
        {
            if (p.Zone == Zone.Stock)
            {
                list.Add(new PilePeer(owner, p, 0, "Draw from stock"));
                continue;
            }
            var cards = b.Stack(p);
            for (int i = 0; i < cards.Count; i++)
            {
                bool hidden = p.Zone == Zone.Column && (b.Peaks ? b.Kind == Kind.TriPeaks && !b.Exposed(p.Index) : i < b.Hidden[p.Index]);
                list.Add(new PilePeer(owner, p, cards.Count - i, $"{p}: {(hidden ? "Face-down card" : new Card(cards[i]).ToString())}"));
            }
            if (cards.Count == 0)
                list.Add(new PilePeer(owner, p, 0, $"Empty {p}"));
        }
        return list;
    }
    sealed class PilePeer(TableSurface owner, Place place, int count, string name) : AutomationPeer, IInvokeProvider
    {
        public void Invoke() => owner.Dispatcher.Invoke(() => owner.AccessibleClick(place, count));
        public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Invoke ? this : null;
        protected override string GetNameCore() => name; protected override string GetClassNameCore() => "Card"; protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
        protected override string GetAcceleratorKeyCore() => ""; protected override string GetAccessKeyCore() => ""; protected override string GetAutomationIdCore() => name; protected override Rect GetBoundingRectangleCore() => Rect.Empty; protected override List<AutomationPeer>? GetChildrenCore() => null; protected override Point GetClickablePointCore() => new(double.NaN, double.NaN); protected override string GetHelpTextCore() => "Invoke to select or play this card"; protected override string GetItemStatusCore() => ""; protected override string GetItemTypeCore() => "Card"; protected override AutomationPeer? GetLabeledByCore() => null; protected override AutomationOrientation GetOrientationCore() => AutomationOrientation.None; protected override bool HasKeyboardFocusCore() => false; protected override bool IsContentElementCore() => true; protected override bool IsControlElementCore() => true; protected override bool IsEnabledCore() => !owner.InputBlocked; protected override bool IsKeyboardFocusableCore() => false; protected override bool IsOffscreenCore() => false; protected override bool IsPasswordCore() => false; protected override bool IsRequiredForFormCore() => false; protected override void SetFocusCore() => owner.Focus();
    }
}
