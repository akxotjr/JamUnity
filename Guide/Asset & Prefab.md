# Overview

- `world_templates.json`
	- world template entrypoint

- `world_archetypes.json`
	- world content assembly entrypoint
	- per-world :
		- `scene_key`
		- `actor_archetypes_key`
		- `physics_asset_key`
		- `physics_level_key`
	
- Unity
	- `JUSceneManager` read `world_templates.json`
	- world archetype 를 통해 `scene_key` 등 content key resolve
	- world scene 은 Unity 전용 binding

- shared data
	- 서버/클라 공용 계약
	- no Unity path
	- [[Shared Data Schema]]

---
# 기준 원칙

### 1. shared data(json) 이 항상 source of truth

- Unity 의 `ScriptableObject` 는 원본이 아닌 다음과 같아야한다.
	- cache
	- binding
	- editor convenience
	- shared sub-definition reuse

### 2. shared 구조가 "재사용 단위" 로 독립 의미가 있을 때만 `ScriptableObject` 사용

- 단순 row editor 를 위해 `ScriptableObject` 사용하지 않음
- 재사용되고, 여러 템플릿에서 공유되거나 Unity object ref 편집 이점이 클 때만 사용

### 3. 자동화는 shared cache 갱신까지만, Unity binding 은 보존

- import/load 의 역할
	- json 읽기
	- cache row 갱신
	- missing entry 생성
	- stale/orphan 표시

- import/load 가 하면 안되는것
	- prefab 연결 덮어쓰기
	- visual 수동 연결 덮어쓰기
	- scene 구조 임의 변경

---
# 데이터별 모델 개요

| data                | src                     | unity-side                                         |
| ------------------- | ----------------------- | -------------------------------------------------- |
| actor archetype     | `actor_archetypes.json` | SO cache DB : <br>`ActorViewDatabase.asset`        |
| physics asset       | `physics_asset.json`    | SO cache DB :<br>`ActorPhysicalViewDatabase.asset` |
| physics level asset | `physics_level.json`    | scene authoring                                    |
| world template      | `world_templates.json`  | inspector/editor window                            |
| world archetype     | `world_archetypes.json` | inspector/editor window                            |

---

# 자동화 및 수동 연결 경계

  ## 자동화해야 하는 것

  ### 1. world_templates.json 로드

  - JUSceneManager가 shared world template 목록 import
  - policy/runtime template cache 갱신

  ### 2. world_archetypes.json 로드

  - world content assembly cache 갱신
  - scene/content key resolve 대상 생성

  ### 3. actor_archetypes.json 로드

  - ActorViewDatabase row cache 갱신
  - 새 archetype entry 생성
  - orphan 표시

  ### 4. physics_asset.json 로드

  - shared definition cache 갱신
  - named entry upsert
  - 새 shared data 생성 가능

  ### 5. validation

  - desc/key/name mismatch
  - missing binding
  - prefab 구조 오류
  - shared ref mismatch

>shared contract -> Unity cache 반영은 자동화

  ## 수동으로 남겨야 하는 것

  ### 1. actor prefab 연결

  - ActorViewDatabase.actorPrefab
  - importer가 절대 덮어쓰면 안 됨

  ### 2. visual 구성

  - third-party prefab 연결
  - Visual child 보정
  - renderer hierarchy

  ### 3. physics prefab authoring의 세부 조합

  - 어떤 JUCctBodyData를 쓸지
  - 어떤 shape를 연결할지
  - behavior config 선택

  ### 4. world scene 연결

  - world_templates/world_archetypes import 후
  - 실제 Unity scene asset 연결

>Unity-specific binding/authoring은 수동


---

  - world_templates.json, world_archetypes.json, actor_archetypes.json
    -> JSON 원본 + Unity DB/cache + 수동 binding

  - physics_asset.json
    -> JSON 원본 + shared sub-definition은 SO cache/editor 사용

  - physics_level.json
    -> scene authoring 원본 surface + JSON save/load

  즉
  row 데이터는 JSON 중심,
  재사용 shared definition만 SO,
  placement는 scene 중심
