extends ColorRect

@export_file("*.tscn") var next_scene = "res://scenes/main_menu.tscn"

var transitioning := false

func _ready() -> void:
	color = Color(0, 0, 0, 0)
	mouse_filter = Control.MOUSE_FILTER_IGNORE


func fade_and_change_scene() -> void:
	if transitioning:
		return

	transitioning = true

	var tween = create_tween()

	tween.tween_property(self, "color:a", 1.0, 3)

	await tween.finished

	get_tree().change_scene_to_file(next_scene)
