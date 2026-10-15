// App Tracking Transparency, called from Assets/Scripts/Core/Tracking.cs: the system window that asks whether ads
// may use the device's advertising id. Status: 0 not asked yet, 1 restricted, 2 denied, 3 allowed.
#import <AppTrackingTransparency/AppTrackingTransparency.h>

extern "C" int FarmTrackingStatus()
{
    return (int)[ATTrackingManager trackingAuthorizationStatus];
}

extern "C" void FarmTrackingRequest()
{
    [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {}];
}
