import random

def generate(data):
    x = random.randint(
import random

def generate(data):
    total = random.randint(10, 100)
    active = random.randint(1, total)

    data['params']['total'] = total
    data['params']['active'] = active

    data['correct_answers']['result'] = active
1, 10)
    data['params']['x'] = x
    data['correct_answers']['result'] = x * 2  # set correct answer
