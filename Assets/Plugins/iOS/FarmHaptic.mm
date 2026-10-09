// A short tap of the Taptic Engine, called from Assets/Scripts/Core/Haptics.cs.
// kind: 0 light, 1 medium, 2 "success" (two quick taps)
#import <UIKit/UIKit.h>

extern "C" void FarmHaptic(int kind)
{
    if (kind == 2)
    {
        UINotificationFeedbackGenerator *generator = [[UINotificationFeedbackGenerator alloc] init];
        [generator notificationOccurred:UINotificationFeedbackTypeSuccess];
    }
    else
    {
        UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:(kind == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleLight)];
        [generator impactOccurred];
    }
}
