using aaa;
using ActualUtils;
using SerializableTypes; //remanente de cuando los 3 serializables estaban en Utils.cs pero AUn se usa para otras cosas probablemente por el enum stages
using SerializableTypes.Biology;
using StandartUtilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// Contolador principal del microbio en juego ademas tiene IA para NPC
/// aunque son muy tontos por ahora
/// ademas  aunquie se llame cell controller es Microbio no celula es un animal microscopico no
/// una celula pero sieopre me confundo
/// 
/// </summary>

public class CellController : MonoBehaviour
{
	[Header("ParametrosIA")]
	public bool isAI;
	public string ID = "0";
	public float RBDisableDistance = 150f;
	[Header("Referencias")]
	public RectTransform Cursor;         // Cursor UI (en pantalla)
	public PartsDatabase Parts;
	public Material BaseMat;
	public Transform Cam;
	public Transform BG;
	[Header("Cursor")]
	public float CursorSpeed = 10f;      // Sensibilidad del cursor UI

	[Header("Input")]
	public float YCamOffset = 10;
	public InputActionAsset inputActions;
	public float BaseSpeedMultiplier;
	public float SpeedMultiplier;
	private InputAction MoveMicrobe;
	private InputAction moveCursorAction;
	public bool isOnCreatureStage = false; //esto acirvara en el futuro el salto
	[Header("PlayInfo")]
	public float Health = 20;
	public float Hunger = 100;
	public float HungerMultiplier = 1;
	public float MaxHealth = 20;
	public float CurrentEvoPoints = 0;
	public float MaxEvoPointsGotStat = 0;
	public float StageProgress = 0;
	public Diets CreatureDiet;
	public GéneroBiológico CurrentGen = GéneroBiológico.None;
	public double PlayTime = 0;
	private Vector2 cursorPosition = Vector2.zero;
	private Vector3 targetPosition;
	private float wanderRadius = 5f;      // radio de deambulación
	public float viewRadius = 0;
	public SizeRespectPlayer SizeRespect = SizeRespectPlayer.igual;
	public BehaviourStats Behaviour;
#pragma warning disable CS0108 // El miembro oculta el miembro heredado. Falta una contraseña nueva
	public Rigidbody rigidbody;
#pragma warning restore CS0108 // El miembro oculta el miembro heredado. Falta una contraseña nueva
	public static Dictionary<CellController, string> CellsAndIDS = new Dictionary<CellController, string>();
	public static List<CellController> Players = new List<CellController>();
	[SerializeField]Color Normalcolor;
	InputActionMap map;
	private void OnEnable()
	{
		if (isAI) return;
		map = inputActions.FindActionMap("CellMov", true);
		map.Enable();

		MoveMicrobe = map.FindAction("L", true);
		moveCursorAction = map.FindAction("R", true);

		moveCursorAction.performed += OnMoveCursor;


		


		moveCursorAction.performed += ctx => MoveCursor(ctx.ReadValue<Vector2>(), ctx.control.device);
	}
	public bool isPlayer => !isAI;
	private void Start()
	{

		SetupMicrobe();
		if (isPlayer)
		{
			Saver.LoadFlags.Clear();//limpiar las flags de carga para que no se repitan en el futuro

		}
	}

	private void OnDisable()
	{
		if (isAI)
			targetPosition = GetRandomWanderPosition();

		if (isAI) return;
		var map = inputActions.FindActionMap("CellMov", true);
		map.Disable();

		// Desuscripción correcta en OnDisable
		moveCursorAction.performed -= OnMoveCursor;

	}

	private void LateUpdate()
	{
		if (isAI) return;
		if (Pointer.current != null && Cursor != null)
		{
			Vector2 PointerScreenPos = Pointer.current.position.ReadValue();
			Vector2 localPoint;

			RectTransform parentRect = Cursor.parent as RectTransform;

			// Usar null para cámara si el Canvas es Screen Space Overlay
			Camera uiCamera = null;
			Canvas canvas = Cursor.GetComponentInParent<Canvas>();
			if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
				uiCamera = canvas.worldCamera;

			bool valid = RectTransformUtility.ScreenPointToLocalPointInRectangle(
				parentRect,
				PointerScreenPos,
				uiCamera,
				out localPoint
			);

			if (valid)
			{
				cursorPosition = localPoint;
			}
			if (Cursor.TryGetComponent<Image>(out var Eñe))
			{
				Eñe.enabled = false;
			}
		}
		if (Pointer.current == null)
		{
			if (Cursor.TryGetComponent<Image>(out var Eñe))
			{
				Eñe.enabled = true;
			}
		}

		// Mover el cursor UI
		if (Cursor != null)
		{
			Cursor.anchoredPosition = cursorPosition;
		}
	}

	private void Update()
	{
		if (!CellsAndIDS.ContainsKey(this))
		{
			ID = (string.IsNullOrEmpty(ID) || string.IsNullOrWhiteSpace(ID)) ? MicrobeData.GenerateMicrobeID(BaseData) : ID;
			CellsAndIDS.Add(this, ID);
		}
		if (isAI && Players.Contains(this))
			Players.Remove(this);	 
		if (!isAI && !Players.Contains(this))
			Players.Add(this);

		if (isAI)
		{
			CellController NearestPlayer = null;
			if (Players!=null)
			{
				if (Players.Count > 0)
				{
					Players = Players.Where(p => p != null).ToList(); // Filtrar jugadores nulos
					var f = Players.OrderBy(a => Vector3.Distance(a.transform.position, transform.position));
					NearestPlayer = f.FirstOrDefault();
				}
			}
			if (NearestPlayer != null)
			{
				if (rigidbody == null)
					rigidbody = GetComponent<Rigidbody>();

				if (rigidbody == null) { Debug.Log(name + "NULL RB");
					rigidbody = gameObject.AddComponent<Rigidbody>();
						}
				//desactivar el rigidbody si el jugador esta muy lejos para ahorrar recursos
				rigidbody.isKinematic = (Vector3.Distance(transform.position, NearestPlayer.transform.position) > RBDisableDistance)
				; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ; ;
					
				
			}

		}
	}


	
	private void OnMoveCursor(InputAction.CallbackContext ctx) => MoveCursor(ctx.ReadValue<Vector2>(), ctx.control.device);

	private void FixedUpdate()
	{
		PlayTime += Time.fixedDeltaTime;
		Hunger -= Time.fixedDeltaTime*HungerMultiplier;
		Hunger = Mathf.Clamp(Hunger, 0, 100);
		var pos = transform.position;
		pos.y = 0f;
		transform.position = (pos);
		//ia tonta comer y moverse hacia la comida mas cercana dentro de su rango de vision, si no hay comida se mueve a una posicion aleatoria dentro de un radio de 5 unidades
		if (isAI)
		{
			// Obtener todas las bocas de los hijos
			MouthComp[] mouths = GetComponentsInChildren<MouthComp>();
			if (mouths.Length == 0)
			{
				if (TryGetComponent<DestroyWithTimer>(out var tim))
				{

					//Debug.LogWarning("AI sin bocas detectadas se van a morir de inanicion en T-" + (tim.Timer-tim.AliveTime));
				}
				else
				{
					//Debug.LogWarning("AI sin bocas detectadas se van a morir de inanicion");
					tim = gameObject.AddComponent<DestroyWithTimer>();
					tim.Timer = 10; //10 segs
					return;
				}
			}
			else
			{
				if (TryGetComponent<DestroyWithTimer>(out var time))
				{
					time.Timer = int.MaxValue;
					time.AliveTime = double.NegativeInfinity;
					CreatureDiet = Diets.Omnivore; //va a asumir que se vovio omnivoro;
				}
			}

				// Detectar comida en rango
				float scaledViewRadius = viewRadius * ((transform.localScale.x + transform.localScale.y + transform.localScale.z) / 3);
			Collider[] hits = Physics.OverlapSphere(transform.position, scaledViewRadius);

			FoodComp closestFood = null;
			MouthComp closestMouthToFoodPiece = null;
			MouthComp closestMouthToPrey = null;
			CellController ClosestThing = null; //para la depredacion 
			float closestDist = Mathf.Infinity;
			bool ChosePreyOverFood = false;
			bool isThereAnyFood = false;
			bool isThereAnyPrey = false;
			float DistToFood = Mathf.Infinity;
			float DistToPrey = Mathf.Infinity;
			foreach (var hit in hits)
			{
				if (hit.TryGetComponent<FoodComp>(out var food))
				{
					if (!MouthComp.IsFoodCompatibleWithDiet(food.tipo, CreatureDiet))
						continue;

					// Buscar la boca más cercana a este alimento
					foreach (var mouth in mouths)
					{
						float dist = Vector3.Distance(mouth.transform.position, food.transform.position);
						if (dist < closestDist)
						{
							closestDist = dist;
							closestFood = food;
							closestMouthToFoodPiece = mouth;
							isThereAnyFood = true;
							DistToFood = dist;
						}
					}
				}
				if (CreatureDiet == Diets.Omnivore || CreatureDiet == Diets.Carnivore)
				{
					if (hit.TryGetComponent<CellController>(out var cell) && cell != this)
					{
						

						foreach (var mouth in mouths)
						{
							bool dobreak = false;
							if (mouth.TryGetComponent<MouthComp>(out var mouthComp))
								if (mouthComp.ComidasQuePuedeComer == Diets.Herbivore)//no queremos que intente comer con una voca herbivora xd
									continue;
							//si ESTO ES predate
							float PersonalSpaceRadius = viewRadius * (this.Behaviour.Territoriaklity / 100) - 0.1f;

							float dist = Vector3.Distance(mouth.transform.position, cell.transform.position);
							if (dist < closestDist && this.SizeRespect >= cell.SizeRespect)
							{
								//aqui pondre el calculo de probabilñidad para predar ...
								float Bra = StdUtils.Math.Remap(Behaviour.Bravery, -100, 100, 0, 1);
								float Ag = StdUtils.Math.Remap(Behaviour.Angrssivness, -100, 100, 0, 1);
								float Hun = StdUtils.Math.Remap(Hunger, 0, 100, 0, 1);
								float chan = (Ag * 0.4f) + (Hun * 0.4f) + (Bra * 0.2f);
								chan = StdUtils.Math.Clamp01Fancy(chan); //si excies mathf pero se ve raro meter algo de otra libreria en una pared de una
								StdUtils.Randomness.ExecuteWithProbability(chan, pre);
								void pre()
								{
									closestDist = dist;
									ClosestThing = cell;
									closestMouthToPrey = mouth;
									isThereAnyPrey = true;
									DistToPrey = dist;

								}
							}
							else if (dist < PersonalSpaceRadius && this.SizeRespect >= cell.SizeRespect)
							{
								//aqui pondre el calculo de probabilñidad para predar ...
								float Bra = StdUtils.Math.Remap(Behaviour.Bravery, -100, 100, 0, 1);
								float Ag = StdUtils.Math.Remap(Behaviour.Angrssivness, -100, 100, 0, 1);
								float Hun = StdUtils.Math.Remap(Hunger, 0, 100, 0, 1);
								float chan = (Ag * 0.4f) + (Hun * 0.2f) + (Bra * 0.4f);
								chan = StdUtils.Math.Clamp01Fancy(chan); //si excies mathf pero se ve raro meter algo de otra libreria en una pared de una
								StdUtils.Randomness.ExecuteWithProbability(chan, pre);
								void pre()
								{
									closestDist = dist;
									ClosestThing = cell;
									closestMouthToPrey = mouth;
									isThereAnyPrey = true;
									DistToPrey = dist;
									dobreak = true;

								}
							}
							if (dobreak)
								break;
						}
					}
				}
			}
			if (isThereAnyFood)
			{
				if (isThereAnyPrey)
				{
					if (DistToPrey < DistToFood + Random.value)
					{
						ChosePreyOverFood = true;
					}
				}
				else
				{
									ChosePreyOverFood = false; //indentacion exagerada xD
				}
			}else if (isThereAnyPrey)
			{
				ChosePreyOverFood = true;
			}
			// Establecer objetivo desde la boca más cercana
			if (closestFood != null && closestMouthToFoodPiece != null && !ChosePreyOverFood)
			{
				targetPosition = closestFood.transform.position;
				// Opcional: mover el microbio de forma que la boca llegue primero
				Vector3 offset = closestMouthToFoodPiece.transform.position - transform.position;
				targetPosition -= offset;
				targetPosition.y = 0;
			}else if (ClosestThing != null && closestMouthToPrey != null)
			{
				targetPosition = ClosestThing.transform.position;
				Vector3 offset = closestMouthToPrey.transform.position - transform.position;
				targetPosition -= offset;
				targetPosition.y = 0;
				ChosePreyOverFood = true;
			}
			else if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
			{
				targetPosition = GetRandomWanderPosition();
			}

			// Moverse hacia el objetivo
			Vector3 direction = (targetPosition - transform.position).normalized;
			direction.y = 0; // ignorar altura para mover solo en XZ
			transform.Translate(direction * (BaseSpeedMultiplier * SpeedMultiplier) * Time.fixedDeltaTime, Space.World);

			// Rotar suavemente hacia el objetivo solo en Y
			if (direction != Vector3.zero)
			{
				Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
				transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 0.1f);

			}
		}


		// Control manual
		if (!isAI && MoveMicrobe != null && MoveMicrobe.IsPressed())
		{
			if (!ImDiyingPLeaseStopTringTOMakeMeDieAgain)
			{
				Vector2 direction = MoveMicrobe.ReadValue<Vector2>();
				Vector3 movimiento = direction.To3DXZ() * (BaseSpeedMultiplier * SpeedMultiplier) * Time.fixedDeltaTime;

				// Mover el microbio
				rigidbody.AddForce(movimiento, ForceMode.VelocityChange);

				// Rotar suavemente hacia el objetivo
				if (direction != Vector2.zero)
					transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction.To3DXZ(), Vector3.up), 0.1f);
				if (!isOnCreatureStage)
				{
					Cam.position = transform.position + new Vector3(0, YCamOffset, 0);
					BG.position = transform.position + new Vector3(0, -8.62f, 0);
				}
				//Debug.Log($"Movimiento por FixedUpdate: {movimiento} (m por frame)");
				//Debug.Log($"Velocidad real estimada (m/s): {rigidbody.velocity}");

				float velocidadReal = movimiento.magnitude / Time.fixedDeltaTime;

			}
		}
		else if (!isAI && MoveMicrobe != null && !MoveMicrobe.IsPressed())
		{
			float drag = 3f;

			if (rigidbody != null)
				rigidbody.velocity *= Mathf.Exp(-drag * Time.fixedDeltaTime);
			if (!isOnCreatureStage)
			{
				Cam.position = transform.position + new Vector3(0, YCamOffset, 0);
				BG.position = transform.position + new Vector3(0, -8.62f, 0);
			}
	

		}

	}



	//voy a seguir comentando todo aunque no tenga sentido por que hay gente que dice que comentar todo es cosa de IA :)
	//Metodo para obtener una posición aleatoria para la IA TONTISIMA (si es MUY tonta) que deambula
	private Vector3 GetRandomWanderPosition()
	{
		Vector2 circle = Random.insideUnitCircle * wanderRadius;
		Vector3 pos = transform.position + new Vector3(circle.x, 0, circle.y);
		return pos;
	}

	//mueve cursor
	private void MoveCursor(Vector2 input,InputDevice a)
	{
		//Debug.Log(a.GetType().ToString());
		if (!(a is not Pointer))
		{
			//Debug.Log("Adsfd");
			cursorPosition += input * CursorSpeed;
		}
		else SetCursor();
	}
	void SetCursor()
	{
		cursorPosition = Pointer.current.position.value;
	}
	public MicrobeData BaseData;

	enum YDirs
	{
		Frente,
		Izquierda,
		Derecha,
		Atras
	}


	/// <summary>
	/// Configura el/la Microbi@ 
	/// 
	/// 
	/// 
	/// 
	/// 
	/// pd si uso Aroba 
	/// en vez de X para genero neutral :) ademas Microbix es raro
	/// </summary>
	void SetupMicrobe()
	{
		Vector3 OldPos = transform.position;
		BaseData = LoadMicrobe();
		if (BaseData.DATA_VERSION == -1)
		{
			Debug.LogWarning("ESTAS cargando un microbio de Alpha 3.1 o anterior, puede que no funcione correctamente");
		}
		else if (BaseData.DATA_VERSION > DevInfo.CurrentCreatureDataVersion)
		{
			Debug.LogWarning("El Microbio que estas intentando cargar es de una version mas nueva que la del juego, puede que no funcione correctamente");
			
		}
		if (Saver.LoadFlags == null)
			Saver.LoadFlags = new List<string>();

		if (BaseData.DATA_VERSION != -1)
			BaseData.RotateMicrobeEuler(new(0, 0, 0));
		else if (Saver.LoadFlags.Contains("MicroveSaver"))
		{
			Debug.Log("MicroveSaver flag detected, rotating microbe ??? degrees");
			Vector3 ñ =  new Vector3(0,-0,0);
			Debug.Log("Rotating microbe " + ñ + " degrees");
			BaseData.RotateMicrobeEuler(ñ);

		}
		else
			BaseData.RotateMicrobeEuler(new(0, 180, 0));
		MeshRenderer renderer = GetComponent<MeshRenderer>();
		if (renderer == null)
			renderer = gameObject.AddComponent<MeshRenderer>();
		Material mat = new Material(BaseMat);
		transform.position = Vector3.zero;
		// Determinar género si hay ambos disponibles
		if (BaseData.HasMale)
		{
			CurrentGen = StandartUtilities.StdUtils.Randomness.CoinFlip() ?
						 GéneroBiológico.Female : // ES UNA NIÑA
						 GéneroBiológico.Male; // ES UN NIÑO
		}
		else CurrentGen = GéneroBiológico.Female;	
		if (Saver.HasLoadedAnySave() && !isAI)
		{
			var CD = Saver.CurrentGame.CellGameData;
			CurrentGen = CD.Gender;
			StageProgress = CD.Progress;
			MaxEvoPointsGotStat = CD.MaxDNA_Got;
			Health = CD.PlayerHealth;
			CurrentEvoPoints = CD.DNA_Amount;
			PlayTime = Saver.CurrentGame.PlayTime;
		}
		if (CurrentGen == GéneroBiológico.Male && !BaseData.HasMale)
		{
			CurrentGen = GéneroBiológico.Female; //arreglar bug de que si el microbio no tiene genero masculino pero el save si lo tiene se rompia todo
		}
		// Seleccionar color y partes según género

		var partsList = new List<SerializedPartData>(); 

		if (CurrentGen == GéneroBiológico.Female || CurrentGen == GéneroBiológico.None)
		{
			Normalcolor = BaseData.FemaleColor;
			partsList = BaseData.PartsF;
		}
		else if (GéneroBiológico.Male == CurrentGen) // GéneroBiológico.Male
		{
			Normalcolor = BaseData.MaleColor;
			partsList = BaseData.PartsM;
		}

		mat.color = Normalcolor;
		renderer.material = mat;
		int HeCount=0; //no no es cuenta de helio
		int CaCount=0; // no no es cuenta calcio
		int OmCount=0; 
		int i = 0;
		// Instanciar las partes
		foreach (var ff in partsList)
		{
			var GOP = Parts.GetPartByID(ff.Id).prefab;
			if (GOP.activeInHierarchy == false)
				GOP.SetActive(true);
			var meshI = GOP.GetComponent<MeshFilter>();
			var Ren = GOP.GetComponent<MeshRenderer>();
			var GO = new GameObject(i.ToRoman());
			GO.transform.SetPositionAndRotation(ff.transform.Pos, Quaternion.Euler(ff.transform.Rot));
			GO.transform.localScale = ff.transform.Scale;
			GO.transform.SetParent(transform, true);
			var red = GO.AddComponent<MeshRenderer>();
			var meshf = GO.AddComponent<MeshFilter>();
			meshf.mesh = meshI.sharedMesh;
			red.materials = Ren.sharedMaterials;
			//try commentado por que es mas facil ver la stacktrace sin el try catch aunque no es tan seguro pero bueno
			//try
			{
				if (Parts.GetPartByID(ff.Id) is BiologicalPart bio && bio.function == BiologicalPartFunction.Mouth)
				{

					var col = GO.GetOrAddComponent<MeshCollider>();
					if (col == null)
						col = GO.AddComponent<MeshCollider>();
					col.convex = true;
					col.isTrigger = true;
					/*var rb = GO.GetOrAddComponent<Rigidbody>();
					if (rb == null) rb = GO.AddComponent<Rigidbody>();
					rb.useGravity = false;
					rb.isKinematic = true;
					*/
					var MC = GO.GetOrAddComponent<MouthComp>();
					if (MC == null)GO.AddComponent<MouthComp>();
					MC.cellController = this;
					MC.Is2D = false;
					MC.Trigger = true; ;
					MC.DamageAmount = bio.attackPower;
					if (bio.tags.Contains("Carn"))
					{
						MC.ComidasQuePuedeComer = Diets.Carnivore; // CARNITAS
						CaCount++;
					}
					if (bio.tags.Contains("Herb"))
					{
						MC.ComidasQuePuedeComer = Diets.Herbivore; //ensalada fea
						HeCount++;
					}
					if (bio.tags.Contains("Omn"))
					{
						MC.ComidasQuePuedeComer = Diets.Omnivore; //ensalada con carne o Tacos de carnitas normales

						OmCount++;
					}
				}
				if (Parts.GetPartByID(ff.Id)is BiologicalPart bioa &&( bioa.function == BiologicalPartFunction.Weapon || bioa.categories.Contains(PartCategories.Defense) ))
				{
					var col = GO.GetOrAddComponent<MeshCollider>();
					if (col == null)
					{
						
						if (GO.TryGetComponent<MeshFilter>(out var filt))
						{
							col = GO.AddComponent<MeshCollider>();
							col.sharedMesh = filt.mesh.CreateMicrobePartCollider().ScaleMesh(new Vector3(1.7f, 1, 1.7f));
						}
						
					}
					col.convex = true;

					var rb = GO.GetOrAddComponent<Rigidbody>();
					if (rb == null)
					{
						rb = GetComponent<Rigidbody>();

						if (rb == null )
						rb = gameObject.AddComponent<Rigidbody>();
					}
					rb.useGravity = false;
					rb.isKinematic = true;
				}
			}/* catch(System.Exception ex) 
			{
				Debug.Log(ex)
				;
			}*/
			i++;
		}
		if (HeCount > 0 && CaCount == 0)
		{
			CreatureDiet = Diets.Herbivore;
		}
		if (CaCount > 0 && HeCount == 0)
		{
			CreatureDiet = Diets.Carnivore;
		}
		if (HeCount > 0 && CaCount > 0 || OmCount > 0)
		{
			CreatureDiet = Diets.Omnivore;
		}
		if (HeCount == 0 && CaCount == 0 && OmCount == 0)
		{
			CreatureDiet = Diets.none;
		}
		SpeedMultiplier = CalculateSpeedMultiplier(BaseData, CurrentGen);
		viewRadius = CalculateViewRadius(LoadMicrobe(), CurrentGen);
		// Configurar mesh
		MeshFilter meshFilter = GetComponent<MeshFilter>();
		if (meshFilter == null)
			meshFilter = gameObject.AddComponent<MeshFilter>();
		// Mesh --> Mesh......... confuso ¿verdad?
		var mesh = (UnityEngine.Mesh)BaseData.Mesh; // mesh es del tipo StandartUtilities.StdUtils.Serializable.Mesh
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		mesh.RecalculateTangents();
		meshFilter.mesh = mesh;
		ID = MicrobeData.GenerateMicrobeID(BaseData);
		transform.position = OldPos;
		if (!isAI)
			PlayerManager.RegisterPlayer(this, Stages.Microbe);
		if (!TryGetComponent<Rigidbody>(out rigidbody))
		{
			rigidbody = gameObject.AddComponent<Rigidbody>();

		}

		if (rigidbody == null)
		{
			rigidbody = gameObject.AddComponent<Rigidbody>();
			if (!TryGetComponent<MeshCollider>(out var MS))
			{
				MS = gameObject.AddComponent<MeshCollider>();
			
			}

			MS.sharedMesh = BaseData.CreateMicrobeBodyCollider();
			rigidbody.isKinematic = false;
			rigidbody.useGravity = false;
			MS.convex = true;
			if (!isAI)
			{
				rigidbody.freezeRotation = true;

			}
		}
		else
		{
			if (!TryGetComponent<MeshCollider>(out var MS))
			{
				MS = gameObject.AddComponent<MeshCollider>();

			}

			rigidbody.isKinematic = false;
			rigidbody.useGravity = false;
			MS.convex = true;
			if (!isAI)
			{
				rigidbody.freezeRotation = true;

			}
		}
	}

	/// <summary>
	/// Carga El Microbio en base al paquete recibido
	/// o crea uno nuevo para casos de emergencia
	/// </summary>
	/// <returns>Un Microbio nueva o cargada</returns>
	MicrobeData LoadMicrobe()
	{
		string BAseOBJ = "# 8 vertices del cubo\r\nv -1 -1 -1\r\nv  1 -1 -1\r\nv  1  1 -1\r\nv -1  1 -1\r\nv -1 -1  1\r\nv  1 -1  1\r\nv  1  1  1\r\nv -1  1  1\r\n\r\n# 12 triángulos (2 por cara) - normales invertidas\r\n# Cara frontal\r\nf 3 2 1\r\nf 4 3 1\r\n\r\n# Cara trasera\r\nf 7 8 5\r\nf 6 7 5\r\n\r\n# Cara izquierda\r\nf 8 4 1\r\nf 5 8 1\r\n\r\n# Cara derecha\r\nf 7 6 2\r\nf 3 7 2\r\n\r\n# Cara superior\r\nf 7 3 4\r\nf 8 7 4\r\n\r\n# Cara inferior\r\nf 6 5 1\r\nf 2 6 1\r\n";
		MicrobeData Tempdata;
		var EmergencyMEsh = StandartUtilities.StdUtils.Serializable.Mesh.FromObjString(BAseOBJ);
		Tempdata = new MicrobeData("AAAAA",
								  "AAAA",
								  false,
								  reproductionTypes.SingleCell,
								  ReproductionMethod.SplitIn2,
								  new List<SerializedPartData>() {
									  new("0", new StdUtils.Serializable.Transform(Vector3.forward, Quaternion.identity.eulerAngles, Vector3.one)),
									  new("-1", new StdUtils.Serializable.Transform(Vector3.up, Quaternion.identity.eulerAngles, Vector3.one)) 
								  },
								  null,
								  Color.magenta,
								  Color.blue,
								  new() { new() { radius = 3 } }, mesh: EmergencyMEsh);

		MicrobeData ReturnData = null;
		if (CrossScenePackageSender.Instance == null) ReturnData = Tempdata;
		if (!CrossScenePackageSender.Instance.IsThereAnyTypedMailForMe<MicrobeData>(gameObject, out var Mail))
		{
			if (!Saver.HasLoadedAnySave())
				ReturnData = Tempdata;
			else
			{
				if (Saver.TryToLoadLastMicrobeRevision(Saver.CurrentSaveName, out var MC))
				{
					ReturnData = MC;
				}
				else ReturnData = Tempdata;
			}

		}
		else 
		{ 
			ReturnData = Mail[0].Contents;
			CrossScenePackageSender.Instance.DeleteMyPackage(Mail[0]);
			HMail = true;
		}
		return ReturnData;
	}
	bool HMail= false;
	float CalculateSpeedMultiplier(MicrobeData MicrobeData, GéneroBiológico género)
	{

		List <SerializedPartData> Tempdata;
		if (MicrobeData.HasMale) 
		{
			Tempdata = Tempdata = género switch
			{
				GéneroBiológico.None => MicrobeData.PartsF,
				GéneroBiológico.Male => MicrobeData.PartsM,
				GéneroBiológico.Female => MicrobeData.PartsF,
				_ => MicrobeData.PartsF,
			};
			
		}else Tempdata = MicrobeData.PartsF;
		float Mult = 0;
		foreach (var part in Tempdata)
		{
			var PP = Parts.GetPartByID(part.Id);
			if (PP is BiologicalPart bioPart)
			{
				Mult += bioPart.movementBoost;
			}
		}

		return 1+(Mult*(0.125f));
	}
	float CalculateViewRadius(MicrobeData MicrobeData, GéneroBiológico género)
	{

		List<SerializedPartData> Tempdata;
		if (MicrobeData.HasMale)
		{
			Tempdata = Tempdata = género switch
			{
				GéneroBiológico.None => MicrobeData.PartsF,
				GéneroBiológico.Male => MicrobeData.PartsM,
				GéneroBiológico.Female => MicrobeData.PartsF,
				_ => MicrobeData.PartsF,
			};

		} else Tempdata = MicrobeData.PartsF;
		List<float> Rad = new();
		foreach (var part in Tempdata)
		{
			var PP = Parts.GetPartByID(part.Id);
			if (PP is BiologicalPart bioPart)
			{ try
				{
					if (bioPart.function == BiologicalPartFunction.eye)
						Rad.Add(float.Parse(bioPart.Stats.GetValue("ViewRadius")));
				} catch (System.Exception)
				{

				}
			}
		}
		if (Rad.Count == 0)
		{
			Rad.Add(0);
			Rad.Add(0);
			Rad.Add(0);
			Rad.Add(0);
			Rad.Add(0);
		}	
		return Mathf.Max(Rad.ToArray());

	}
	private void OnDestroy()
	{
		if (!isAI && PlayerManager.Player == this)
			PlayerManager.UnRegisterPlayer();
	}
	bool ImDiyingPLeaseStopTringTOMakeMeDieAgain;
	internal void Damage(float damageAmount, DamageType DamageType)
	{
		if (inmortal)
			return;

		Health -= damageAmount;
		if (Health <= 0)
			DIE( DamageType);
		StartCoroutine(DamageTimer());
	}
	void DIE(DamageType DamageType)
	{
		if (ImDiyingPLeaseStopTringTOMakeMeDieAgain)
			return;
		FoodSpawner Spwn = FindAnyObjectByType<FoodSpawner>();
		if (!isAI)
		{
			Saver.CurrentGame.Actions.Add(new() { Path = HistoryPaths.Neutral, Tipo = ActionType.Die, propieties = new() { }, Tags = new[] { $"DED.{DamageType}" } });
			Spwn.SpawnFood(transform.position, 5, Diets.Carnivore);
			
			StartCoroutine(RespawnTimer());
			if (BaseData.HasMale)
			{
				CurrentGen = StandartUtilities.StdUtils.Randomness.CoinFlip() ?
						 GéneroBiológico.Female : // ES UNA NIÑA
						 GéneroBiológico.Male; // ES UN NIÑO
				Normalcolor = CurrentGen == GéneroBiológico.Male ? BaseData.MaleColor : BaseData.FemaleColor;
			}

			
		}
		else
		{
			Spwn.SpawnFood(transform.position, 5, Diets.Carnivore);
			Destroy(this.gameObject);
		}
		ImDiyingPLeaseStopTringTOMakeMeDieAgain = true;
	}

	public IEnumerator RespawnTimer ()
	{
		Hide();
		yield return new	 WaitForSecondsRealtime(5);
		Health = MaxHealth;
		transform.position = Vector3.zero;
		UnHide();
		ImDiyingPLeaseStopTringTOMakeMeDieAgain = false;

	}
	bool inmortal;
	public float rotateAmnt = -90;

	public IEnumerator DamageTimer()
	{
		var rend = GetComponent<Renderer>();
		inmortal = true;

		if (rend != null)
		{
			rend.material.color = Color.red;
		}

		yield return new WaitForSecondsRealtime(1);

		if (rend != null)
		{
			rend.material.color = Normalcolor;
		}

		inmortal = false;
	}
	void Hide()
	{
		if (TryGetComponent<Renderer>(out var MyRd))
		{
			MyRd.enabled = false;
		}
		foreach (Transform child in transform)
		{
			if (child.TryGetComponent<Renderer>(out var rd))
			{
				rd.enabled = false;
			}
		}
	}
	void UnHide()
	{
		if (TryGetComponent<Renderer>(out var MyRd))
		{
			MyRd.enabled = !false;
		}
		foreach (Transform child in transform)
		{
			if (child.TryGetComponent<Renderer>(out var rd))
			{
				rd.enabled = !false;
			}
		}
	}


}

public enum SizeRespectPlayer
{
	enano = -3,
	MINUSCULO = -2,
	pequeño = -1,
	igual = 0,
	grande,
	GIGANTE,
	COLOSAL,
}
public enum DamageType
{
	None = 0,
	Predator,
	Hunger,
	Poison,
	Electricity,

}

/// <summary>
/// guarda los stats de comprotameinto de uan criatura 
/// pueden variar   de individuo en individuo por eso es un struct
/// cada float va de -100 a +100  la variabiulidad entre misma especie 
/// es de -10 a +10   
/// </summary>
[Serializable]
public struct BehaviourStats
{
	public float Angrssivness; // agresivo xd 
	public float Movility; //aka flojera si es -100 ay que flojera mejor me quedo aqui  +100 es DEVO MOVERME POOR TODOS LADOOOS
	public float Territoriaklity; // Teritorialidad  porque a algunos uqieren estar solos 0 a 100
	public float Opurtunism; //oportunismo porque OH mira esos 2 estan pelenaodlse me como lo quye quede
	public float Bravery; //-100 Miedeso  + 100 Valiente... xd no se mas que decir... 

}
