# 구글 플레이 비공개 테스트 준비

이 문서는 「마지막 번역가」를 구글 플레이 비공개 테스트(closed testing)에 올리는 순서를 정리한다.
키 만들기, 비밀번호, 플레이 콘솔 계정과 약관 동의는 개발자가 직접 한다.

## 1. 앱 정보 (코드에 이미 들어 있음)

| 항목 | 값 | 바꾸는 곳 |
|---|---|---|
| 앱 ID | `com.s2agu.lasttranslator` | `BuildSetup.AppId` (한 번 올리면 못 바꾼다) |
| 앱 이름 | 마지막 번역가 | `BuildSetup.AppName` |
| 버전 이름 | `0.1.0v1 (Beta)` | `BuildSetup.Version`, `Release`, `Stage` |
| 버전 코드 | 101 | `BuildSetup.AndroidCode` = 100 + `Release` (올릴 때마다 `Release`를 1씩 올린다) |
| 대상 SDK | 설치된 가장 높은 API | `BuildSetup.Apply` |
| 아키텍처 | ARM64, IL2CPP | `BuildSetup.Apply` |

## 2. 업로드 키 만들기 (처음 한 번)

키 파일은 프로젝트 폴더 **밖**에 두고, 잃어버리지 않게 따로 백업한다.
키를 잃어버리면 같은 앱에 업데이트를 올릴 수 없다 (플레이 앱 서명을 쓰면 업로드 키는 재설정 요청이 가능).

```powershell
& "D:\Unity Hub\6000.6.5f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -genkeypair -v -keystore D:\Keys\lasttranslator.keystore -alias upload -keyalg RSA -keysize 2048 -validity 10000
```

비밀번호와 이름 정보는 keytool이 직접 묻는다.

## 3. AAB 빌드

빌드하는 창에서만 환경 변수를 잡는다 (비밀번호를 파일에 적지 않는다).

```powershell
$env:LT_KEYSTORE = "D:\Keys\lasttranslator.keystore"
$env:LT_KEY_ALIAS = "upload"
$env:LT_KEYSTORE_PASS = Read-Host "keystore 비밀번호"
$env:LT_KEY_PASS = Read-Host "key 비밀번호"
& "D:\Unity Hub\6000.6.5f1\Editor\Unity.exe" -batchmode -quit -projectPath D:\Fork\LastTranslator -executeMethod LastTranslator.EditorTools.BuildSetup.BuildAndroidBundle -logFile D:\Fork\LastTranslator\Logs\aab.log
```

결과물: `Builds/Android/LastTranslator.aab`. 환경 변수가 없으면 개발용 키로는 AAB를 만들지 않고 멈춘다.
유니티 에디터 메뉴 `Last Translator > Build > Build Android (AAB, Google Play)`로도 같은 빌드를 할 수 있다.

## 4. 플레이 콘솔에서 할 일

1. 앱 만들기: 이름 「마지막 번역가」, 게임, 무료.
2. **앱 콘텐츠**
   - 개인정보처리방침 URL: `https://zindalredda.github.io/LastTranslator/privacy.html`
     (원본은 이 폴더의 `privacy.html`. gh-pages에 올려야 주소가 열린다)
   - 광고: 없음
   - 데이터 보안: 수집하는 데이터 없음, 공유하는 데이터 없음
   - 콘텐츠 등급 설문: 폭력·성적 내용·도박 없음. 군사 긴장, 치매 가족, 정체성 상실을 다루는 이야기
   - 타깃 연령: 13세 이상 권장
3. **스토어 등록정보**: 짧은 설명, 자세한 설명, 아이콘 512×512, 그래픽 이미지 1024×500, 휴대전화 스크린샷 2장 이상
4. **테스트 > 비공개 테스트**: 트랙 만들기 → 테스터 이메일 목록 → 새 버전에 AAB 올리기 → 검토 제출
5. 개인 개발자 계정은 프로덕션 신청 전에 테스터 12명 이상이 14일 넘게 비공개 테스트에 참여해야 한다 (정책은 바뀔 수 있으니 콘솔 안내를 따른다).

## 5. 버전 올리기

새 빌드를 올릴 때마다 `BuildSetup.Release`를 1 올린다. 버전 코드가 같으면 플레이 콘솔이 거부한다.
대본이 바뀐 버전에서도 세이브는 이어진다 (바뀐 장면은 그 장면 처음부터, `StoryRunner.BeginAtKnot`).
