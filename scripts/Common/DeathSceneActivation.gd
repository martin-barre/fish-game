
extends Node3D

@export var speed: float = 0.5

func _process(delta: float) -> void:
	await get_tree().create_timer(1.5).timeout
	position.y -= delta * speed


func start_transition() -> void:
	pass
