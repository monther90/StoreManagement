# Rulesets (حماية `main` و `develop`)

الملفان [`protect-main.json`](./protect-main.json) و [`protect-develop.json`](./protect-develop.json) يطبّقان قواعد الحماية الصارمة المتفق عليها في فريق **StoreManagement**:

| إعداد GitHub | الحالة | التوضيح |
|---|---|---|
| Enforcement Status | `active` | القواعد مفعّلة فوراً |
| Target Branches | `main` / `develop` | حماية فرعي الإنتاج والتطوير |
| Require a pull request before merging | ON | ممنوع الـ Push المباشر نهائياً للجميع |
| Required approving reviews | `1` | يجب وجود موافقة قبل الدمج |
| Require review from Code Owners | ON | بفضل `* @monther90` في `CODEOWNERS`، موافقة **@monther90** إلزامية ولا تكفي موافقة أي عضو آخر |
| Dismiss stale pull request approvals | ON | أي تعديل جديد بعد الموافقة يُلغي الموافقة القديمة وتُعاد المراجعة |
| Require conversation resolution | ON | يجب إغلاق/حل جميع تعليقات المراجعة قبل الدمج |
| Block force pushes | ON (`non_fast_forward`) | منع `git push --force` |
| Restrict deletions | ON (`deletion`) | منع حذف `main` أو `develop` |
| Bypass list | **Admin role فقط (`@monther90`)** بنمط `pull_request` | يتيح للـ Admin دمج الـ PRs التي فتحها بنفسه (مثل `develop -> main`) بعد مراجعتها، بدون السماح بالـ Push المباشر، وبدون أي صلاحية Bypass لأعضاء الـ Write (`علي` و `محمد`) |

## طريقة التفعيل اليدوي من GitHub UI
1. افتح `Settings` ← `Rules` ← `Rulesets` ← `New ruleset` ← `Import a ruleset`.
2. ارفع ملف `protect-main.json` وتأكد أن `Enforcement status = Active` واضغط `Create`.
3. كرر نفس الخطوة مع ملف `protect-develop.json`.
4. (اختياري بعد استقرار الاختبارات) يمكن تفعيل `Require status checks to pass` وربطها بـ `CI / build-and-test`.
