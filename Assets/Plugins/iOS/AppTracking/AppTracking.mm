#import <AppTrackingTransparency/AppTrackingTransparency.h>
#import <AdSupport/AdSupport.h>
#import <Foundation/Foundation.h>

// Status mapping matches Apple's enum (ATTrackingManagerAuthorizationStatus):
//   0 = notDetermined, 1 = restricted, 2 = denied, 3 = authorized.
typedef void (*PinFootballATTCallback)(int requestId, int status);

extern "C" int PinFootball_ATT_Status(void)
{
    if (@available(iOS 14, *))
        return (int)[ATTrackingManager trackingAuthorizationStatus];

    // Older iOS versions had no ATT prompt; treat as authorized so the SDK can use IDFA.
    return 3;
}

extern "C" void PinFootball_ATT_Request(int requestId, PinFootballATTCallback callback)
{
    if (callback == NULL)
        return;

    if (@available(iOS 14, *))
    {
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
            callback(requestId, (int)status);
        }];
    }
    else
    {
        callback(requestId, 3);
    }
}
