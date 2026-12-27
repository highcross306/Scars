using System.Runtime.CompilerServices;

// 데이터 속성의 internal set은 테스트와 에디터 도구(데이터 생성)만 쓴다. 게임 코드는 읽기만 한다
[assembly: InternalsVisibleTo("Scars.Tests.EditMode")]
[assembly: InternalsVisibleTo("Scars.Editor")]
