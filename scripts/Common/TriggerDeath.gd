
extends Area3D

@onready var transition = $"../CanvasLayer/ColorRect"

var triggered := false

func _ready() -> void:
	area_entered.connect(_on_area_entered)


func _on_area_entered(area: Area3D) -> void:
	if triggered:
		return

	if area.name == "CameraDetector":
		triggered = true

		print("CAMERA DETECTED !")

		area.get_parent().start_transition()

		transition.fade_and_change_scene()
