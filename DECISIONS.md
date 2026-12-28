# Decisions -- Week 9

**Project:** ApexPost Branch App\
**Repository:** <https://github.com/imsashantnicky/Apex_Post_Logistic>\
**Purpose:** Record the reasoning behind the Week 9 implementation
choices.\
**Measurement status:** The app was tested on Windows and on an Android
emulator. No phone could be connected to the development PC, which is a
virtual machine. What only a phone can measure is marked *open*: the scan
times (D1), the photo sizes of a real camera (D2) and the GPS fixes (D3).\
**Author note:** Claude Code drafted this document from the code and the
screenshots, with the permission of the trainer.

------------------------------------------------------------------------

## D1 --- Barcode library

### Options

-   **ZXing.Net.Maui** --- the current scanner option to evaluate in the
    MAUI app.
-   **BarcodeScanning.Native.Maui** --- an alternative worth comparing
    for native scanning performance and platform support.
-   A platform-specific scanner implementation --- potentially offers
    more platform control, but would add platform-specific code to
    maintain.

### Measurements

Use the same UC4 label, the same phone, and similar lighting. Record the
displayed decode time for each attempt. Mark whether the barcode was
read successfully.

| Attempt | Laptop screen (ms) | Paper label (ms) | Read OK? |
| --- | --- | --- | --- |
| 1 | *open* | *open* | *open* |
| 2 | *open* | *open* | *open* |
| 3 | *open* | *open* | *open* |

-   Did I test `BarcodeScanning.Native.Maui`? No. Only ZXing.Net.Maui was
    built into the app, so there is no speed comparison.
-   Does scanning work on Windows? No. The library has no camera reader
    there. The page says so and the number is typed
    (`docs/week9/windows-fallback-scanner.png`).
-   Does scanning work on Android? Yes on the emulator: the virtual camera
    read a label and the app opened the shipment
    (`docs/week9/android-light/scan-flash-accepted.png`). Its speed is not
    listed, because an emulator says nothing about the speed of a phone.

### Choice

Keep the scanner library that is already integrated unless measurements
or a reproducible platform issue show that changing it provides a clear
benefit. A library change should be based on measured scan speed,
successful reads, Android/Windows compatibility, and maintenance
cost---not only on a theoretical performance claim.

**Choice so far:** ZXing.Net.Maui 0.10.4 stays. It reads the label on
Android and also draws the QR code and the Code 128 barcode of the label
page, so one library does both. The speed on a phone is still to be
measured.

### Trade-off I accepted

Using one shared MAUI scanner integration can reduce duplicated code,
but camera and scanning support may differ by platform. If the selected
library has weaker support on one platform, that limitation must be
documented rather than hidden.

### With more time I would

Repeat the tests with more labels, different barcode sizes, glare, low
light, and different distances. Compare both libraries using the same
device and test conditions before deciding whether migration is
worthwhile.

**Evidence:** `docs/week9/android-light/scan-flash-accepted.png`,
`docs/week9/windows-fallback-scanner.png`\
**Result summary:** reading works on Android and is replaced by typing on
Windows. The times in the table are open: they need a phone.

------------------------------------------------------------------------

## D2 --- Photo quality vs. file size

### Options

-   Save the camera's original photo without resizing or recompressing
    it.
-   Resize and/or compress the photo before saving it.
-   Keep a full-size original for debugging and compare it with the
    version selected for normal use.

### Measurements

Use the same parcel and the same captured photo for the comparison.

| Version | Width x height | File size (KB) |
| --- | --- | --- |
| Full-size original | *open* | *open* |
| Saved version | *open* | *open* |

-   Where is the photo stored? Only on the device, in the folder `intake`
    of the app's own data folder. The API has no photo upload.
-   When are old photos deleted? 30 days after the intake was saved
    (`PhotoRetentionDays` in `Services/IntakeSettings.cs`). The app checks
    at every start and every time an intake is saved. The intake record
    stays, and the details page then shows a placeholder. A photo that no
    saved intake uses is deleted when the next intake is saved.

### Choice

Choose a photo size and quality that keeps parcel labels and relevant
evidence readable while avoiding unnecessarily large files. The final
decision must be based on the two measured file sizes and a visual check
that the important details remain legible.

**Setting in the code:** the longest side is at most 1600 pixels and the
JPEG quality is 75 (`MaximumPhotoPixels` and `PhotoQuality` in
`Services/IntakeSettings.cs`).

**Choice so far:** this setting stays until the two sizes are measured on a
phone.

### Trade-off I accepted

Smaller photos use less storage and bandwidth, but compression or
resizing can remove detail. Full-size photos preserve more detail but
consume more storage and take longer to upload.

Deleting photos after 30 days limits the storage and how long pictures of
parcels stay on the device. After that, a photo can no longer prove the
condition of a parcel; only the condition and the notes remain.

### With more time I would

Test several quality levels with small printed text, barcodes, and
low-light images. I would also ask the business whether 30 days is long
enough for complaints, and keep the photo of a damaged parcel longer.

**Evidence:** `docs/week9/android-light/uc2-intake.png` shows the photo and its
saved size on the intake page.\
**Result summary:** open. The photo in that image comes from the virtual
camera of the emulator, which has much less detail than a real photo, so its
66 KB are not in the table.

------------------------------------------------------------------------

## D3 --- GPS accuracy vs. speed

### Options

-   **Medium accuracy:** a reasonable candidate when approximate
    branch/parcel location is sufficient and a faster fix or lower power
    use is preferred.
-   **High accuracy:** a candidate when a more precise location is
    important, although it can take longer and use more battery.
-   Use the last known location as a fallback, if the app's requirements
    and implementation permit it. A last known location can be stale, so
    it must not be presented as a fresh fix.

### Measurements

Perform three attempts for each combination. Record the time to fix and
the accuracy reported by the device. Keep the phone and test locations
consistent where practical.

| Place | Accuracy mode | Attempt | Time to fix (ms) | Reported accuracy (m) |
| --- | --- | --- | --- | --- |
| Indoors | Medium | 1 | *open* | *open* |
| Indoors | Medium | 2 | *open* | *open* |
| Indoors | Medium | 3 | *open* | *open* |
| Indoors | High | 1 | *open* | *open* |
| Indoors | High | 2 | *open* | *open* |
| Indoors | High | 3 | *open* | *open* |
| Outdoors | Medium | 1 | *open* | *open* |
| Outdoors | Medium | 2 | *open* | *open* |
| Outdoors | Medium | 3 | *open* | *open* |
| Outdoors | High | 1 | *open* | *open* |
| Outdoors | High | 2 | *open* | *open* |
| Outdoors | High | 3 | *open* | *open* |

-   Selected accuracy mode: Medium (`LocationAccuracy` in
    `Services/IntakeSettings.cs`). The intake page has a switch "High
    accuracy (test)" for the comparison.
-   Timeout: 10 seconds (`LocationTimeout` in the same file).
-   Last-known location used? No. The app always asks for a new location.
    Without one in time it says "No location was found in time. Try again
    near a window or outdoors.", and the intake can still be saved.

### Choice

Use the accuracy mode that satisfies the workflow's location needs
without imposing unnecessary wait time. Base the final choice on the
indoor and outdoor measurements. If the app falls back to a last known
location, clearly distinguish that from a newly acquired fix.

**Choice so far:** Medium accuracy, 10 seconds, no last-known location. The
intake only has to show at which counter a parcel was received. The
measurements on a phone must still confirm this.

### Trade-off I accepted

A faster or lower-power location request may be less precise. A
high-accuracy request may improve precision but can take longer,
particularly indoors. GPS accuracy is an estimate and should not be
treated as exact proof of a parcel's position.

### With more time I would

Test at multiple indoor and outdoor locations and under different
network conditions. I would compare medians as well as individual
attempts, and verify how timeout, cancellation, permission denial, and
stale locations are handled.

**Evidence:** `docs/week9/android-light/uc2-intake-location.png` shows the
page with accuracy and time.\
**Result summary:** open. The app was run on an emulator, which gets a
position that is typed in. Its time and its "5 m" are not GPS measurements,
so they are not in the table.

------------------------------------------------------------------------

## D4 --- Permission timing and denial

### Options

-   Request camera/location permission when the user first enters a
    feature that needs it.
-   Request permission earlier, before the feature is used.
-   Explain why a permission is needed and provide a recovery path when
    permission is denied or permanently denied.

### Observations

Run on the Android emulator (Android 16). Each image exists in light and dark.

| Test | Observed result | Screenshot |
| --- | --- | --- |
| Camera refused once | "Permission needed" explains that the camera scans labels and takes photos, with Cancel and Try again | [light](docs/week9/android-light/permission-camera-denied.png), [dark](docs/week9/android-dark/permission-camera-denied.png) |
| Camera denied permanently | "Permission blocked" gives the same reason and offers Open settings | [light](docs/week9/android-light/permission-camera-denied-permanently.png), [dark](docs/week9/android-dark/permission-camera-denied-permanently.png) |
| Location refused once | "Permission needed" explains that the location records where a parcel is received and finds the nearest branch, with Cancel and Try again | [light](docs/week9/android-light/permission-location-denied.png), [dark](docs/week9/android-dark/permission-location-denied.png) |
| Location denied permanently | "Permission blocked" gives the same reason and offers Open settings; the list of branches stays usable | [light](docs/week9/android-light/permission-location-denied-permanently.png), [dark](docs/week9/android-dark/permission-location-denied-permanently.png) |

### Choice

Ask for a permission in context, when the user starts the feature that
requires it, and explain the purpose clearly. If permission is denied,
the app should fail gracefully instead of crashing or pretending the
operation succeeded. If the operating system no longer displays the
permission prompt, guide the user to the system settings where
appropriate.

**Final choice after testing:** the app asks when the feature is opened: the
camera on the scanner page and at Take photo, the location at Mark received
here and Find the nearest branch. `PermissionService` is the only place that
asks. After a refusal the feature has another way: the number can be typed,
the intake can be saved without a photo or a location, and the branches are
listed without distances. The test needed no change.

### Trade-off I accepted

Contextual permission requests can interrupt the workflow at the moment
the feature is needed. Asking too early can confuse users and lead them
to deny access before they understand its purpose.

### With more time I would

Test first-time permission requests, denial, permanent denial,
permission changes made in Android Settings, and returning to the app. I
would verify that camera and GPS failures do not lose already-entered
shipment details.

**Evidence:** the eight images in the table.

------------------------------------------------------------------------

## D5 --- CSV import when rows contain errors

### Options

-   Reject the entire CSV if any row is invalid.
-   Import valid rows and report invalid rows.
-   Import valid rows while separately reporting duplicate/conflict
    responses such as HTTP 409.

### Measurements

`samples/shipments.csv` (14 rows), imported with the Windows app into the
live API. The counts are read from the screenshots below.

| Result | Count |
| --- | --- |
| Valid rows | 10 |
| Invalid rows | 4 |
| Created shipments | 9 |
| HTTP 409 conflicts | 1 |

### Choice

Import the valid rows and report the others.

-   The preview shows the valid and the invalid rows, each invalid one
    with its reason. Invalid rows are never sent.
-   A tracking number that is repeated inside the file is invalid from its
    second row on, and the reason names the first row. Without this check
    the API would answer 409, which looks as if the shipment had existed
    before the import.
-   Each valid row is sent on its own. A 409 or another refusal is shown on
    its row as Refused, counted separately, and the import continues.
-   A file with a wrong header or more than 200 rows is refused as a whole.
    On Android the picker also offers plain text and Excel types, because
    file apps report CSV files that way; the header check refuses the rest.

**Final choice after testing:** the policy above. In the test 9 of the 10
valid rows were created, and `APX-20000001` was refused because it already
existed. The import on the Android emulator gave the same counts.

### Trade-off I accepted

Continuing past invalid rows can save time when a file contains mostly
valid data, but it requires clear row-level feedback so the user knows
what was not imported. Rejecting the whole file is simpler to reason
about, but one bad row can block otherwise valid records.

### With more time I would

Test repeated imports and a connection that fails in the middle of an
import, and check the numbers against the API before the import, so that
a 409 is already visible in the preview. I would ensure the result can be reconciled with the source CSV
without accidentally creating duplicate shipments.

**Evidence:** `docs/week9/windows-light/uc5-preview-invalid.png`,
`docs/week9/windows-light/uc5-result-errors.png`,
`docs/week9/android-light/uc5-result-errors.png`

------------------------------------------------------------------------

## D6 --- Pass the object or pass an ID

### Options

-   Pass the complete `DispatchBag` object when the next operation needs
    the bag's current state or related data.
-   Pass only a stable identifier, such as a bag ID or tracking number,
    when the receiver can retrieve the authoritative record.
-   Pass a small purpose-built DTO when only a limited set of fields is
    required across a boundary.

### Choice

Use an object within a workflow when the caller and receiver need the
same in-memory state and the object is appropriate for that boundary.
Use an identifier when the receiving layer should look up the
authoritative record itself or when only identity is required. Use a DTO
across UI/API or other boundaries when exposing the full domain object
would couple layers unnecessarily.

**In the code** (`src/ApexPost.Branch`):

-   Object: `CloseBagAsync` in `ViewModels/DispatchBagViewModel.cs` passes the
    closed `DispatchBag` to the summary page. The bag exists only on this
    device, so there is no ID that could be looked up. `ScanAsync` in the
    same file passes the open bag to the scanner, which adds parcels to it.
-   ID: `DetailsOf`, `EditOf`, `IntakeOf` and `LabelOf` in `AppRoutes.cs` pass
    only the tracking number. The page loads the shipment from the API, so it
    shows the current state.
-   Shell hands an object over once (`ShellNavigationQueryParameters`) and
    then forgets it.

### Trade-off I accepted

Passing a full object can avoid repeated lookups, but it can also carry
stale state and create tighter coupling. Passing an ID makes the
boundary smaller and allows the receiver to load current state, but adds
a lookup and may require error handling if the record no longer exists.

### With more time I would

Review the app's navigation and service/API boundaries to ensure domain
entities are not accidentally serialized or passed through UI navigation
when a small DTO or identifier would be clearer. I would add tests for
missing IDs and stale state where relevant.

**Evidence:** the methods named above, and
`docs/week9/android-light/uc3-summary.png` for the bag that was passed.

------------------------------------------------------------------------

## D7 --- Dispatch bag rules

### Measurements and observations

Tested on the Android emulator with typed numbers. The limit was set to 2 for
the test and back to 20 afterwards.

| Scenario | Expected | Actual result | Screenshot |
| --- | --- | --- | --- |
| Default limit | A sensible limit without any setting | 20 | [Settings](docs/week9/decisions/d7-default-limit.png) |
| Unknown number | A clear message, nothing added | "There is no shipment APX-20009999."; the count stayed at 1 of 2 | [image](docs/week9/decisions/d7-unknown-number.png) |
| Bag at its limit | The limit is kept | "The bag is full. APX-20000004 was not added. Close the bag first."; 2 of 2 in red | [image](docs/week9/decisions/d7-full-bag.png) |
| Same parcel again | Refused, counted once | "APX-20000001 is already in the bag."; the count stayed at 3, and the summary shows 1 refused duplicate | [image](docs/week9/android-light/uc3-duplicate-rejected.png), [summary](docs/week9/android-light/uc3-summary.png) |
| Limit back to 20 | The setting is saved | 20 | [Settings](docs/week9/decisions/d7-limit-back-to-20.png) |

### Choice

Enforce the configured limit and reject or clearly report unknown and
duplicate tracking numbers. The summary should reflect the actual
accepted items, not failed scans. Confirm each behaviour on the running
app before recording it as a verified result.

**Final choice after testing:** 20 parcels by default, changeable from 1 to
100 in Settings. A new limit counts for the next bag. The scanner first
checks for a duplicate, then for a full bag, and asks the API last, because
the first two need no call.

### Trade-off I accepted

Strict validation prevents overfilled bags and duplicate dispatch
entries, but it can slow down a user who scans the wrong label or needs
to correct an entry. Clear feedback and a safe correction path are
important.

### With more time I would

Test exactly below, at, and above the limit; repeat the same barcode;
scan an unknown code; and reopen the bag summary. I would also test
whether retries or delayed API responses can create duplicates.

**Evidence:** the images in the table.

------------------------------------------------------------------------

## D8 --- Windows fallback

### Observations

Run on Windows 11, on a PC without a camera and without GPS.

| Feature | Observed behaviour on Windows | Evidence |
| --- | --- | --- |
| Scanner (UC1) | "Camera scanning isn't available on this device." The number is typed and used in the same way | [image](docs/week9/windows-fallback-scanner.png) |
| Photo of the intake (UC2) | An image file is chosen instead of taking a photo; it is saved with the intake | [image](docs/week9/windows-fallback-camera.png) |
| Dispatch bag (UC3) | Works completely, with typed numbers | [image](docs/week9/windows-light/uc3-bag-items.png) |
| Label (UC4) | The QR code and the barcode are drawn as on Android | [image](docs/week9/windows-light/uc4-label.png) |
| Location (UC2, UC6) | Windows gives an estimate. When it is not allowed, the page says so and lists the branches without distances | [image](docs/week9/windows-fallback-gps.png) |

### Choice

Keep Windows workflows usable where the platform supports them. Where a
feature requires Android-only hardware or permissions, provide an
explicit, understandable fallback rather than a broken camera preview or
a misleading success state. Describe only the fallback that exists in
the tested build.

**Final choice after testing:** every feature works on Windows. Only the
scanner and the camera have a replacement, typing and choosing a file.
`Services/DeviceCapabilities.cs` is asked first, so nothing is started that
the device can't do.

### Trade-off I accepted

A platform-aware fallback can keep shared workflows available on
Windows, but the experience may not be identical to Android. Separate
platform implementations can improve device integration but increase
maintenance and testing effort.

### With more time I would

Test each workflow on a real Windows target and document which actions
are fully supported, simulated, or unavailable. I would add
platform-specific implementation only where the business requirement
justifies the added complexity.

**Evidence:** the images in the table.

------------------------------------------------------------------------

## Checklist

-   [ ] D1: six scan times on a phone. Open.
-   [ ] D2: a photo of a real camera, original and saved size. Open.
-   [x] D2: storage place and retention.
-   [ ] D3: twelve GPS fixes on a phone. Open.
-   [x] D3: mode, timeout and last-known location.
-   [x] D4: refusal and permanent refusal of both permissions.
-   [x] D5: the counts of the CSV import.
-   [x] D6: files and methods.
-   [x] D7: default limit, full bag, unknown number and duplicate.
-   [x] D8: the behaviour on Windows.
-   [x] Every linked screenshot exists.

The one-line summary of each decision is in
[decisions-summary.txt](docs/week9/decisions-summary.txt). It replaces the
handwritten page, as agreed with the trainer.
